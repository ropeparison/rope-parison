using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed partial class SqlApprovalTests
{
    [SqlServerFact]
    public async Task Both_filters_exclude_unverified_by_default_and_allow_explicit_inclusion()
    {
        using var f = new SqlFixture();
        var pending = (await f.Data.GetRopeByIdAsync(f.RopeId));
        pending.RopeId = 0;
        pending.Name = "Pending rope";
        await f.Service.AddRopeAsync(pending);
        Assert.Equal(f.RopeId, Assert.Single((await f.Service.GetRopes_FilteredAAsync(new()))).RopeId);
        Assert.Equal(f.RopeId, Assert.Single((await f.Service.GetRopes_FilteredBAsync(new()))).RopeId);
        Assert.Equal(2, (await f.Service.GetRopes_FilteredAAsync(new() { IncludeUnverified = true })).Count);
        Assert.Equal(2, (await f.Service.GetRopes_FilteredBAsync(new() { IncludeUnverified = true })).Count);
    }

    [SqlServerFact]
    public async Task Legacy_category_filters_execute_on_SQL_for_every_category()
    {
        using var f = new SqlFixture();
        foreach (var category in Enum.GetValues<Category>())
        {
            using (var db = f.CreateDbContext())
            {
                db.Ropes.Single().Category = category;
                db.SaveChanges();
            }
            var result = (await f.Service.GetRopes_FilteredBAsync(new() { CategoryName = category.ToString(), DiameterMin = 10, DiameterMax = 10 }));
            Assert.Equal(f.RopeId, Assert.Single(result).RopeId);
            Assert.Single((await f.Service.GetRopes_FilteredAAsync(new() { Categorys = new() { category }, DiameterMin = 10, DiameterMax = 10 })));
            Assert.Empty((await f.Service.GetRopes_FilteredBAsync(new() { CategoryName = category.ToString(), DiameterMin = 11 })));
        }
    }

    [SqlServerFact]
    public async Task Category_text_is_normalized_and_unknown_values_never_broaden_results()
    {
        using var f = new SqlFixture();
        Assert.Single((await f.Service.GetRopes_FilteredBAsync(new() { CategoryName = " single " })));
        Assert.Single((await f.Service.GetRopes_FilteredBAsync(new() { CategoryName = " " })));
        Assert.Empty((await f.Service.GetRopes_FilteredBAsync(new() { CategoryName = "Half" })));
        Assert.Empty((await f.Service.GetRopes_FilteredBAsync(new() { CategoryName = "invalid" })));
        Assert.Empty((await f.Service.GetRopes_FilteredBAsync(new() { CategoryName = "999" })));
    }
}
