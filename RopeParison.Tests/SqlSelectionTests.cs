using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed partial class SqlApprovalTests
{
    [SqlServerFact]
    public async Task Omitted_filters_are_unrestricted_but_explicit_empty_selections_match_nothing()
    {
        using var f = new SqlFixture();
        Assert.Single((await f.Service.GetRopes_FilteredAAsync(new())));
        Assert.Empty((await f.Service.GetRopes_FilteredAAsync(new() { Categorys = new() })));
        Assert.Empty((await f.Service.GetRopes_FilteredAAsync(new() { RopeIds = new() })));
        Assert.Single((await f.Service.GetRopes_FilteredAAsync(new() { BrandIds = new() })));
        Assert.Single((await f.Service.GetRopes_FilteredAAsync(new() { Categorys = new() { Category.Single } })));
        Assert.Single((await f.Service.GetRopes_FilteredAAsync(new() { RopeIds = new() { f.RopeId } })));
    }

    [SqlServerFact]
    public async Task Explicit_rope_selection_cannot_bypass_verification_filter()
    {
        using var f = new SqlFixture();
        using (var db = f.CreateDbContext())
        {
            db.Ropes.Single().Verified = false;
            db.SaveChanges();
        }
        var filter = new RopeFilterADto { RopeIds = new() { f.RopeId } };
        Assert.Empty((await f.Service.GetRopes_FilteredAAsync(filter)));
        filter.IncludeUnverified = true;
        Assert.Single((await f.Service.GetRopes_FilteredAAsync(filter)));
        filter.RopeIds.Clear();
        Assert.Empty((await f.Service.GetRopes_FilteredAAsync(filter)));
    }
}
