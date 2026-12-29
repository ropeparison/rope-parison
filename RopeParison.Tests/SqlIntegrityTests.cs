using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RopeParison.Data.Model;
using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed partial class SqlApprovalTests
{
    [SqlServerFact]
    public async Task Missing_ID_reads_and_commands_report_not_found()
    {
        using var f = new SqlFixture();
        int missing = f.RopeId + 100;
        await Assert.ThrowsAsync<RopeNotFoundException>(() => f.Service.GetRopeByIdAsync(missing));
        await Assert.ThrowsAsync<RopeNotFoundException>(() => f.Service.GetRopeById_IncEditSuggestionsAsync(missing));
        await Assert.ThrowsAsync<RopeNotFoundException>(() => f.Service.VerifyRopeAsync(missing, f.Version, TestFixture.VerifyPassword));
        await Assert.ThrowsAsync<RopeNotFoundException>(() => f.Service.RemoveRopeAsync(missing, f.Version, TestFixture.DeletePassword));
        var update = (await f.Data.GetRopeByIdAsync(f.RopeId));
        update.RopeId = missing;
        update.Name = "Missing rope";
        await Assert.ThrowsAsync<RopeNotFoundException>(() => f.Service.UpdateRopeAsync(update, TestFixture.EditPassword));
    }

    [SqlServerFact]
    public async Task Database_rejects_duplicate_insert_even_after_both_callers_check_uniqueness()
    {
        using var f = new SqlFixture();
        var first = (await f.Data.GetRopeByIdAsync(f.RopeId));
        var second = (await f.Data.GetRopeByIdAsync(f.RopeId));
        first.Name = "New name";
        second.Name = "  NEW NAME  ";
        Assert.True(await f.Data.IsRopeNameUniqueAsync(0, first.Name));
        Assert.True(await f.Data.IsRopeNameUniqueAsync(0, second.Name));
        await f.Data.AddRopeAsync(first); // Deliberately bypass preflight validation to exercise the SQL constraint.
        await Assert.ThrowsAsync<DuplicateRopeNameException>(() => f.Data.AddRopeAsync(second));
        using var db = f.CreateDbContext();
        Assert.Equal(2, db.Ropes.Count());
        Assert.Empty(db.RopeCalculatedParameterSets);
        Assert.Equal(2, db.Ropes.Count(r => r.SheathThickness != null));
    }

    [SqlServerFact]
    public async Task Stale_update_cannot_overwrite_another_edit_or_its_calculations()
    {
        using var f = new SqlFixture();
        var first = (await f.Data.GetRopeByIdAsync(f.RopeId));
        var stale = (await f.Data.GetRopeByIdAsync(f.RopeId));
        first.MassPerUnitLength = 65;
        await f.Service.UpdateRopeAsync(first, TestFixture.EditPassword);
        Assert.False(first.RowVersion.SequenceEqual(stale.RowVersion));
        stale.Diameter = 11;
        await Assert.ThrowsAsync<RopeConflictException>(() => f.Service.UpdateRopeAsync(stale, TestFixture.EditPassword));
        var saved = (await f.Data.GetRopeByIdAsync(f.RopeId));
        Assert.Equal(65, saved.MassPerUnitLength);
        Assert.Equal(10, saved.Diameter);
        Assert.Equal(65 / (25 * Math.PI * 1000), saved.RopeCalculatedParameterSet.Density!.Value, 10);
        saved.Diameter = 11;
        await f.Service.UpdateRopeAsync(saved, TestFixture.EditPassword); // A reviewed fresh snapshot can be saved.
        Assert.Equal(11, (await f.Data.GetRopeByIdAsync(f.RopeId)).Diameter);
    }

    [SqlServerFact]
    public async Task Stale_moderation_commands_and_missing_version_are_rejected()
    {
        using var f = new SqlFixture();
        var stale = (await f.Data.GetRopeByIdAsync(f.RopeId));
        var fresh = (await f.Data.GetRopeByIdAsync(f.RopeId));
        fresh.MassPerUnitLength = 65;
        await f.Service.UpdateRopeAsync(fresh, TestFixture.EditPassword);
        await Assert.ThrowsAsync<RopeConflictException>(() => f.Service.VerifyRopeAsync(f.RopeId, stale.RowVersion, TestFixture.VerifyPassword));
        await Assert.ThrowsAsync<RopeConflictException>(() => f.Service.RemoveRopeAsync(f.RopeId, stale.RowVersion, TestFixture.DeletePassword));
        await Assert.ThrowsAsync<RopeConflictException>(() => f.Service.ApproveRopeEditSuggestionAsync(f.SuggestionId, f.RopeId, stale.RowVersion, TestFixture.EditPassword));
        fresh.RowVersion = Array.Empty<byte>();
        await Assert.ThrowsAsync<RopeConflictException>(() => f.Service.UpdateRopeAsync(fresh, TestFixture.EditPassword));
        using var db = f.CreateDbContext();
        Assert.Single(db.RopeEditSuggestions);
        Assert.Equal(65, db.Ropes.Single().MassPerUnitLength);
    }

    [SqlServerFact]
    public async Task Deleting_a_rope_also_removes_its_related_rows_with_a_fresh_version()
    {
        using var f = new SqlFixture();
        using var db = f.CreateDbContext();
        db.Database.ExecuteSqlRaw("INSERT dbo.RopeCalculatedParameterSets (RopeId) SELECT RopeId FROM dbo.Ropes;");
        await f.Service.RemoveRopeAsync(f.RopeId, f.Version, TestFixture.DeletePassword);
        Assert.Empty(db.Ropes);
        Assert.Empty(db.RopeCalculatedParameterSets);
        Assert.Empty(db.RopeEditSuggestions);
    }

    [SqlServerFact]
    public void EF_checks_version_in_SQL_even_if_a_write_happens_after_loading()
    {
        using var f = new SqlFixture();
        using var first = f.CreateDbContext();
        using var second = f.CreateDbContext();
        var stale = first.Ropes.Single();
        var current = second.Ropes.Single();
        current.MassPerUnitLength = 66;
        second.SaveChanges();
        stale.Diameter = 11;
        Assert.Throws<DbUpdateConcurrencyException>(() => first.SaveChanges());
        using var check = f.CreateDbContext();
        Assert.Equal(10, check.Ropes.Single().Diameter);
        Assert.Equal(66, check.Ropes.Single().MassPerUnitLength);
    }

    [SqlServerFact]
    public async Task Duplicate_rename_is_rejected_by_SQL_and_rolls_back()
    {
        using var f = new SqlFixture();
        var other = (await f.Data.GetRopeByIdAsync(f.RopeId));
        other.Name = "Other rope";
        await f.Data.AddRopeAsync(other);
        var update = (await f.Data.GetRopes_AllAsync()).Single(r => r.Name == "Other rope");
        update.Name = " TEST ROPE ";
        await Assert.ThrowsAsync<DuplicateRopeNameException>(() => f.Data.UpdateRopeAsync(update));
        Assert.Equal("Other rope", (await f.Data.GetRopeByIdAsync(update.RopeId)).Name);
    }

    [SqlServerFact]
    public void Migration_refuses_legacy_duplicates_without_removing_data()
    {
        using var f = new SqlFixture();
        using var db = f.CreateDbContext();
        db.GetService<IMigrator>().Migrate("20240206094359_Mig10");
        db.Database.ExecuteSqlRaw("""
            INSERT INTO [Ropes] ([Name], [BrandId], [Category], [Diameter], [MassPerUnitLength], [Verified])
            SELECT UPPER([Name]), [BrandId], [Category], [Diameter], [MassPerUnitLength], [Verified] FROM [Ropes];
            """);
        var error = Assert.Throws<Microsoft.Data.SqlClient.SqlException>(() => db.Database.Migrate());
        Assert.Equal(51002, error.Number);
        Assert.Equal(2, db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM [Ropes]").Single());
        Assert.Contains("20260918090336_RopeNameUniquenessAndConcurrency", db.Database.GetPendingMigrations());
    }
}
