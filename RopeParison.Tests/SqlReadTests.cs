using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RopeParison.Data.Model;
using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed partial class SqlApprovalTests
{
    private static void SeedReadRows(SqlFixture fixture, int count)
    {
        using var db = fixture.CreateDbContext();
        var brandId = db.Brands.Select(b => b.BrandId).Single();
        for (var i = 0; i < count; i++)
            db.Ropes.Add(new Rope
            {
                Name = $"Read {i:D5}", BrandId = brandId, Category = (Category)(i % 5),
                Diameter = 10 + i % 3, MassPerUnitLength = 60, Verified = i % 2 == 0,
                SheathPercentage = i % 2 == 0 ? 40 : null
            });
        db.SaveChanges();
    }

    [SqlServerFact]
    public async Task Pages_count_before_slicing_and_never_overlap_or_lose_rows()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 8);
        f.ReadAudit.Enabled = true;
        var ids = new List<int>();
        var filter = new RopeFilterADto { IncludeUnverified = true };
        for (var skip = 0; skip < 9; skip += 3)
        {
            var page = await f.Service.GetRopesPageAsync(filter, new() { Skip = skip, Take = 3 });
            Assert.Equal(9, page.TotalCount);
            Assert.Equal(3, page.Items.Count);
            ids.AddRange(page.Items.Select(r => r.RopeId));
        }
        Assert.Equal(9, ids.Distinct().Count());
        var beyond = await f.Service.GetRopesPageAsync(filter, new() { Skip = 20, Take = 3 });
        Assert.Empty(beyond.Items);
        Assert.Equal(9, beyond.TotalCount);
        Assert.Equal(0, f.ReadAudit.TrackedCount);
        Assert.Equal(0, f.ReadAudit.SyncReads);
        Assert.Equal(8, f.ReadAudit.AsyncReads); // count plus one bounded data query per page
        Assert.Contains(f.ReadAudit.Sql, sql => sql.Contains("OFFSET") && sql.Contains("FETCH NEXT"));
    }

    [SqlServerFact]
    public async Task Tied_sort_keys_have_a_stable_ID_order_and_sorting_precedes_paging()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 9);
        var filter = new RopeFilterADto { IncludeUnverified = true };
        var first = await f.Data.GetRopesPageAsync(filter, new() { Take = 4, Sorts = new() { new("Diameter", true) } });
        var second = await f.Data.GetRopesPageAsync(filter, new() { Skip = 4, Take = 4, Sorts = new() { new("Diameter", true) } });
        var complete = await f.Data.GetRopesPageAsync(filter, new() { Take = 20, Sorts = new() { new("Diameter", true) } });
        Assert.Equal(complete.Items.Take(8).Select(r => r.RopeId), first.Items.Concat(second.Items).Select(r => r.RopeId));
        Assert.Equal(12, first.Items[0].Diameter);
        foreach (var group in complete.Items.GroupBy(r => r.Diameter))
            Assert.Equal(group.OrderBy(r => r.RopeId).Select(r => r.RopeId), group.Select(r => r.RopeId));
    }

    [SqlServerFact]
    public async Task Both_paged_filters_preserve_verification_empty_selection_and_unknown_category_rules()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 4);
        var a = await f.Data.GetRopesPageAsync(new RopeFilterADto(), new());
        var b = await f.Data.GetRopesPageAsync(new RopeFilterDto(), new());
        Assert.Equal(3, a.TotalCount);
        Assert.Equal(a.Items.Select(r => r.RopeId), b.Items.Select(r => r.RopeId));
        Assert.Equal(5, (await f.Data.GetRopesPageAsync(new RopeFilterADto { IncludeUnverified = true }, new())).TotalCount);
        Assert.Empty((await f.Data.GetRopesPageAsync(new RopeFilterADto { Categorys = new() }, new())).Items);
        Assert.Empty((await f.Data.GetRopesPageAsync(new RopeFilterADto { RopeIds = new() }, new())).Items);
        Assert.Empty((await f.Data.GetRopesPageAsync(new RopeFilterDto { CategoryName = "invalid" }, new())).Items);
    }

    [SqlServerFact]
    public async Task Grid_numeric_text_nested_and_null_filters_execute_before_count_and_paging()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 8);
        var filters = new List<RopeColumnFilter>
        {
            new() { Condition = "or", Children = new()
            {
                new() { Field = "Name", Operator = "startswith", Value = "READ" },
                new() { Field = "Name", Value = "not present" }
            } },
            new() { Field = "Diameter", Operator = "greaterthanorequal", Value = "11" },
            new() { Field = "SheathPercentage", Operator = "isnull" }
        };
        var page = await f.Data.GetRopesPageAsync(new RopeFilterADto { IncludeUnverified = true }, new() { Filters = filters, Take = 1 });
        Assert.Equal(3, page.TotalCount); // indices 1, 5 and 7
        Assert.Single(page.Items);
        Assert.StartsWith("Read", page.Items[0].Name);
        Assert.Null(page.Items[0].SheathPercentage);
    }

    [SqlServerFact]
    public async Task Nested_brand_and_calculated_fields_translate_to_SQL()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 5);
        var page = await f.Data.GetRopesPageAsync(new RopeFilterADto { IncludeUnverified = true }, new()
        {
            Filters = new()
            {
                new() { Field = "Brand.Name", Operator = "contains", Value = "BRAND" },
                new() { Field = "RopeCalculatedParameterSet.Area", Operator = "greaterthan", Value = "90" }
            },
            Sorts = new() { new("RopeCalculatedParameterSet.Area", true) }, Take = 1
        });
        Assert.Equal(3, page.TotalCount); // diameters 11, 12 and 11
        Assert.Equal(12, Assert.Single(page.Items).Diameter);
    }

    [SqlServerFact]
    public async Task Category_display_labels_filter_and_sort_with_the_mapper_labels()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 5);
        var filter = new RopeFilterADto { IncludeUnverified = true };
        var page = await f.Data.GetRopesPageAsync(filter, new() { Sorts = new() { new("Category.DisplayName") } });
        Assert.Equal(page.Items.OrderBy(r => r.Category?.DisplayName).Select(r => r.Category?.DisplayName), page.Items.Select(r => r.Category?.DisplayName));
        var halfTwin = await f.Data.GetRopesPageAsync(filter, new() { Filters = new() { new() { Field = "Category.DisplayName", Value = "Half and Twin" } } });
        Assert.Equal(Category.HalfTwin, Assert.Single(halfTwin.Items).Category?.Category);
    }

    [SqlServerFact]
    public async Task Excel_choices_come_from_all_matching_SQL_rows_and_include_null()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 5);
        var filter = new RopeFilterADto { IncludeUnverified = true };
        var page = new RopeTableQuery { Take = 1, Skip = 1 };
        var names = await f.Data.GetRopeColumnValuesAsync(filter, page, "Name");
        Assert.Equal(6, names.Count);
        var percentages = await f.Data.GetRopeColumnValuesAsync(filter, page, "SheathPercentage");
        Assert.Contains(null, percentages);
        Assert.Contains(40d, percentages);
        var categories = await f.Data.GetRopeColumnValuesAsync(filter, page, "Category.DisplayName");
        Assert.Contains("Half and Twin", categories);
    }

    [SqlServerFact]
    public async Task Chart_query_returns_all_matching_rows_independently_of_a_table_page()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 12);
        var filter = new RopeFilterADto { IncludeUnverified = true };
        var page = await f.Data.GetRopesPageAsync(filter, new() { Take = 3 });
        var series = await f.Service.GetRopes_FilteredAAsync(filter);
        Assert.Equal(13, series.Count);
        Assert.Equal(3, page.Items.Count);
        Assert.Equal(page.TotalCount, series.Count);
    }

    [SqlServerFact]
    public async Task Over_limit_series_fails_explicitly_but_paged_tables_still_work()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, RopeReadLimits.MaximumSeriesRows);
        var filter = new RopeFilterADto { IncludeUnverified = true };
        await Assert.ThrowsAsync<RopeReadLimitException>(() => f.Data.GetRopes_FilteredAAsync(filter));
        var page = await f.Data.GetRopesPageAsync(filter, new() { Take = 50 });
        Assert.Equal(RopeReadLimits.MaximumSeriesRows + 1, page.TotalCount);
        Assert.Equal(50, page.Items.Count);
    }

    [SqlServerFact]
    public async Task Read_methods_use_async_untracked_queries_and_lookup_projection_avoids_joins()
    {
        using var f = new SqlFixture();
        f.ReadAudit.Enabled = true;
        await f.Data.GetRopeByIdAsync(f.RopeId);
        await f.Data.GetRopeById_IncEditSuggestionsAsync(f.RopeId);
        await f.Data.GetRopes_AllAsync();
        await f.Data.GetRopes_All_IncEditSuggestionsAsync();
        await f.Data.GetRopes_VerifiedAsync(true);
        await f.Data.GetRopes_WithEditSuggestionsAsync();
        var options = await f.Data.GetRopeOptionsAsync(RopeLookupMode.WithSuggestions);
        Assert.Equal(f.RopeId, Assert.Single(options).RopeId);
        Assert.DoesNotContain("JOIN", f.ReadAudit.Sql.Last(), StringComparison.OrdinalIgnoreCase);
        var brands = new RopeParison.Data.Services.BrandDataService(f);
        Assert.Single(await brands.GetAllBrandsAsync());
        await brands.GetBrandByIdAsync(1);
        await brands.GetBrandByNameAsync("Test brand");
        Assert.Equal(0, f.ReadAudit.SyncReads);
        Assert.Equal(0, f.ReadAudit.TrackedCount);
        Assert.True(f.ReadAudit.AsyncReads >= 10);
    }

    [SqlServerFact]
    public async Task Cancelled_read_never_executes_SQL()
    {
        using var f = new SqlFixture();
        f.ReadAudit.Enabled = true;
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Data.GetRopesPageAsync(new RopeFilterADto(), new(), cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Data.GetRopeByIdAsync(f.RopeId, cancellation.Token));
        Assert.Equal(0, f.ReadAudit.AsyncReads);
        Assert.Equal(0, f.ReadAudit.SyncReads);
    }

    private sealed class ReadQueryAudit : DbCommandInterceptor
    {
        public bool Enabled { get; set; }
        public int SyncReads { get; private set; }
        public int AsyncReads { get; private set; }
        public int TrackedCount { get; set; }
        public List<string> Sql { get; } = new();
        public Action<string>? OnAsyncRead { get; set; }
        public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
        {
            if (Enabled) { SyncReads++; throw new InvalidOperationException("A query used synchronous database I/O."); }
            return result;
        }
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (Enabled) { AsyncReads++; Sql.Add(command.CommandText); OnAsyncRead?.Invoke(command.CommandText); }
            return ValueTask.FromResult(result);
        }
    }
}
