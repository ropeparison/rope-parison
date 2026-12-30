using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RopeParison.Data;
using RopeParison.Logic.Calculations;
using RopeParison.Logic.Http.V1;
using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed partial class SqlApprovalTests
{
    private const string LegacyBaseline = "20260918143951_GroupedRopeEditSubmissions";
    private const string ComputedBaseline = "20261229103400_ComputedRopeMeasurements";

    private static string Script(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file));

    private static bool HasLegacyTable(DataContext db) => db.Database
        .SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE name = 'RopeCalculatedParameterSets'").Single() == 1;

    [SqlServerFact]
    public async Task Manual_releases_are_repeatable_and_remove_only_the_stored_calculations()
    {
        using var f = new SqlFixture();
        using var db = f.CreateDbContext();
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.False(HasLegacyTable(db));
        SeedReadRows(f, 2);
        db.GetService<IMigrator>().Migrate(LegacyBaseline);
        Assert.Equal(3, db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM dbo.RopeCalculatedParameterSets").Single());
        db.Database.ExecuteSqlRaw("UPDATE dbo.RopeCalculatedParameterSets SET SheathThickness = 2;");
        var remove = Script("Remove-LegacyCalculations.sql");
        Assert.Equal(51015, Assert.Throws<SqlException>(() => db.Database.ExecuteSqlRaw(remove)).Number);
        Assert.True(HasLegacyTable(db));
        var apply = Script("Apply-ComputedMeasurements.sql");
        db.Database.ExecuteSqlRaw(apply);
        db.Database.ExecuteSqlRaw(apply);
        Assert.Equal(1, V1RopeMapper.Read(await f.Data.GetRopeByIdAsync(f.RopeId)).Calculated.RadialSheathThicknessMm!.Value, 10);
        db.Database.ExecuteSqlRaw(remove);
        db.Database.ExecuteSqlRaw(remove);
        var history = Script("Add-RopeHistory.sql");
        db.Database.ExecuteSqlRaw(history);
        db.Database.ExecuteSqlRaw(history);
        Assert.Empty(db.Database.GetPendingMigrations());
        Assert.False(HasLegacyTable(db));
        Assert.Equal(3, db.Ropes.Count());
        Assert.Single(db.RopeEditSuggestions);
        var rope = await f.Data.GetRopeByIdAsync(f.RopeId);
        Assert.Equal(1, rope.RopeCalculatedParameterSet.SheathThickness!.Value, 10);
        rope.Diameter = 12;
        rope.RopeCalculatedParameterSet.SheathThickness = 999;
        await f.Data.UpdateRopeAsync(rope);
        Assert.Equal(1.2, (await f.Data.GetRopeByIdAsync(f.RopeId)).RopeCalculatedParameterSet.SheathThickness!.Value, 10);
    }

    [SqlServerFact]
    public void Legacy_table_removal_stops_when_another_object_uses_it()
    {
        using var f = new SqlFixture();
        using var db = f.CreateDbContext();
        db.GetService<IMigrator>().Migrate(ComputedBaseline);
        db.Database.ExecuteSqlRaw("CREATE VIEW dbo.OtherConsumer AS SELECT RopeId FROM dbo.RopeCalculatedParameterSets;");
        var remove = Script("Remove-LegacyCalculations.sql");
        Assert.Equal(51019, Assert.Throws<SqlException>(() => db.Database.ExecuteSqlRaw(remove)).Number);
        Assert.True(HasLegacyTable(db));
        // The next release script needs this removal first.
        Assert.Equal(51025, Assert.Throws<SqlException>(() => db.Database.ExecuteSqlRaw(Script("Add-RopeHistory.sql"))).Number);
        Assert.Equal(2, db.Database.GetPendingMigrations().Count());
        db.Database.ExecuteSqlRaw("DROP VIEW dbo.OtherConsumer;");
        db.Database.ExecuteSqlRaw(remove);
        Assert.False(HasLegacyTable(db));
    }

    [SqlServerFact]
    public void Invalid_sources_block_upgrade_and_subsequent_invalid_updates()
    {
        using var f = new SqlFixture();
        using var db = f.CreateDbContext();
        db.GetService<IMigrator>().Migrate(LegacyBaseline);
        db.Database.ExecuteSqlRaw("UPDATE dbo.Ropes SET SheathPercentage = 100;");
        var error = Assert.Throws<SqlException>(() => db.Database.ExecuteSqlRaw(Script("Apply-ComputedMeasurements.sql")));
        Assert.Equal(51011, error.Number);
        Assert.Contains(ComputedBaseline, db.Database.GetPendingMigrations());
        db.Database.ExecuteSqlRaw("UPDATE dbo.Ropes SET SheathPercentage = NULL;");
        db.Database.Migrate();
        Assert.Throws<SqlException>(() => db.Database.ExecuteSqlRaw("UPDATE dbo.Ropes SET Diameter = 0;"));
        Assert.Throws<SqlException>(() => db.Database.ExecuteSqlRaw("UPDATE dbo.Ropes SET MassPerUnitLength = -1;"));
        Assert.Throws<SqlException>(() => db.Database.ExecuteSqlRaw("UPDATE dbo.Ropes SET SheathPercentage = 101;"));
        Assert.Null(db.Ropes.Single().SheathThickness);
    }

    [SqlServerFact]
    public async Task All_measurements_follow_source_changes_and_match_the_calculator_and_API()
    {
        using var f = new SqlFixture();
        using var db = f.CreateDbContext();
        foreach (var input in new RopeMeasurements[] { new(10, 65, 36), new(9.7, 59, null), new(8.3, 42, 31.5), new(12, 90, 70) })
        {
            db.Database.ExecuteSqlInterpolated($"""
                UPDATE dbo.Ropes SET Diameter = {input.DiameterMillimetres},
                    MassPerUnitLength = {input.MassGramsPerMetre}, SheathPercentage = {input.SheathPercentage}
                WHERE RopeId = {f.RopeId}
                """);
            var expected = RopeCalculator.Calculate(input);
            var result = V1RopeMapper.Read(await f.Data.GetRopeByIdAsync(f.RopeId)).Calculated;
            Match(expected.Area, result.AreaMm2);
            Match(expected.Density, result.DensityGramsPerMm3);
            Match(expected.CoreDiameter, result.CoreDiameterMm);
            Match(expected.CoreArea, result.CoreAreaMm2);
            Match(expected.SheathArea, result.SheathAreaMm2);
            Match(expected.SheathThickness, result.RadialSheathThicknessMm);
        }

        static void Match(double? expected, double? result)
        {
            if (expected.HasValue) Assert.Equal(expected.Value, result!.Value, 10);
            else Assert.Null(result);
        }
    }

    [SqlServerFact]
    public async Task Computed_values_support_nested_filters_sorting_distinct_choices_and_ranges()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 5);
        var selection = new RopeFilterADto { IncludeUnverified = true };
        foreach (var name in new[] { "Area", "Density", "SheathArea", "SheathThickness", "CoreArea", "CoreDiameter" })
        {
            var key = "RopeCalculatedParameterSet." + name;
            var values = await f.Data.GetRopeColumnValuesAsync(selection, new(), key);
            var page = await f.Data.GetRopesPageAsync(selection, new()
            {
                Filters = [new() { Field = key, Operator = "greaterthan", Value = "0" }],
                Sorts = [new(key, true)], Take = 1
            });
            Assert.Equal(name is "Area" or "Density" ? 6 : 4, page.TotalCount);
            var calculated = Assert.Single(page.Items).RopeCalculatedParameterSet;
            var value = typeof(RopeCalculatedParameterSetDto).GetProperty(name)!.GetValue(calculated);
            Assert.Equal(values.OfType<double>().Max(), Assert.IsType<double>(value));
        }
        var range = await f.Data.GetRopesPageAsync(new RopeFilterDto
            { SheathThicknessMin = 0.99, SheathThicknessMax = 1.01 }, new());
        Assert.Equal(f.RopeId, Assert.Single(range.Items).RopeId);
    }
}
