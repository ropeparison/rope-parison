using RopeParison.Logic.Http.V1;
using RopeParison.Protocol.Http.V1;
using Xunit;

namespace RopeParison.Tests;

public sealed partial class SqlApprovalTests
{
    [SqlServerFact]
    public async Task V1_query_adapter_preserves_SQL_publication_empty_selections_and_category_sorting()
    {
        using var f = new SqlFixture(); SeedReadRows(f, 8);
        var request = new RopePageRequest { Take = 3, Sorts = new[] { new RopeSortRequest { Field = "category" }, new RopeSortRequest { Field = "diameterMm", Descending = true } } };
        var page = await f.Service.GetRopesPageAsync(V1ReadMapper.Selection(request.Selection), V1ReadMapper.Page(request));
        Assert.Equal(5, page.TotalCount); Assert.Equal(3, page.Items.Count);
        Assert.All(page.Items.Select(V1RopeMapper.Read), r => Assert.True(r.Verified));
        var none = await f.Service.GetRopesPageAsync(V1ReadMapper.Selection(new() { RopeIds = Array.Empty<int>() }), V1ReadMapper.Page(request));
        Assert.Empty(none.Items);
    }

    [SqlServerFact]
    public async Task V1_edit_adapter_preserves_grouped_submission_versions_and_real_approval()
    {
        using var f = new SqlFixture();
        var current = await f.Service.GetRopeByIdAsync(f.RopeId);
        Assert.NotNull(current.Brand);
        var values = new RopeValues { Name = current.Name!, BrandId = current.Brand.BrandId, Category = ApiCategory.Single,
            DiameterMm = 12, MassPerMetreGrams = 62, SheathPercentage = 36, ImpactForce80kgOneStrandKn = 8,
            StaticElongation80kgOneStrandPercentage = 8, DynamicElongation80kgOneStrandPercentage = 30, DropsBeforeBreak80kgOneStrand = 6 };
        Assert.NotNull(current.Brand);
        var proposed = V1RopeMapper.Proposal(new() { ExpectedVersion = VersionToken.Encode(current.RowVersion), Values = values }, current, current.Brand);
        await f.Service.SubmitRopeEditSuggestionAsync(current, proposed);
        var moderation = V1RopeMapper.Moderate(await f.Service.GetRopeById_IncEditSuggestionsAsync(f.RopeId));
        var group = Assert.Single(moderation.Submissions, s => s.GroupId.HasValue);
        Assert.Equal(2, group.Changes.Count);
        await f.Service.ApproveRopeEditSuggestionAsync(group.Id, f.RopeId, VersionToken.Decode(group.ExpectedVersion), TestFixture.EditPassword);
        var updated = await f.Service.GetRopeByIdAsync(f.RopeId);
        Assert.Equal(12, updated.Diameter); Assert.Equal(62, updated.MassPerUnitLength);
        Assert.NotEqual(current.RowVersion, updated.RowVersion);
        Assert.NotNull(updated.Brand);
        Assert.Throws<RopeParison.Protocol.RopeConflictException>(() => V1RopeMapper.Proposal(new() { ExpectedVersion = moderation.Rope.Version, Values = values }, updated, updated.Brand));
    }
}
