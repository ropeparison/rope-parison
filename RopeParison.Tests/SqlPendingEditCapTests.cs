using System.Net;
using System.Net.Http.Json;
using RopeParison.Protocol;
using RopeParison.Protocol.Http.V1;
using Xunit;

namespace RopeParison.Tests;

public sealed partial class SqlApprovalTests
{
    // The fixture's legacy row is one submission. The rest are whole groups.
    private static void SeedPendingSubmissions(SqlFixture f, int submissions) =>
        SeedPendingChanges(f, f.RopeId, 1 + (submissions - 1) * ChangesPerGroup);

    private static int PendingSubmissions(SqlFixture f)
    {
        using var db = f.CreateDbContext();
        var rows = db.RopeEditSuggestions.Where(s => s.RopeId == f.RopeId).Select(s => s.SubmissionId).ToList();
        return rows.Count(id => id == null) + rows.Where(id => id != null).Distinct().Count();
    }

    private static async Task<bool> SubmitDiameterAsync(SqlFixture f, int ropeId, double diameter)
    {
        var rope = await f.Data.GetRopeByIdAsync(ropeId);
        var proposal = await f.Data.GetRopeByIdAsync(ropeId);
        proposal.Diameter = diameter;
        return await f.Service.SubmitRopeEditSuggestionAsync(rope, proposal);
    }

    [SqlServerFact]
    public async Task Pending_submission_cap_blocks_only_new_edits_to_the_full_rope()
    {
        const int cap = RopeWriteLimits.MaximumPendingSubmissionsPerRope;
        using var f = new SqlFixture();
        var second = await f.Data.GetRopeByIdAsync(f.RopeId);
        second.RopeId = 0;
        second.Name = "Second rope";
        await f.Service.AddRopeAsync(second);
        SeedPendingSubmissions(f, cap - 1);
        Assert.True(await SubmitDiameterAsync(f, f.RopeId, 11.1));
        Assert.Equal(cap, PendingSubmissions(f));

        var error = await Assert.ThrowsAsync<PendingEditLimitException>(() => SubmitDiameterAsync(f, f.RopeId, 11.2));
        Assert.Contains("50 edits waiting for review", error.Message);
        Assert.Equal(cap, PendingSubmissions(f));
        Assert.False(await SubmitDiameterAsync(f, f.RopeId, (await f.Data.GetRopeByIdAsync(f.RopeId)).Diameter));
        var other = (await f.Data.GetRopes_AllAsync()).Single(r => r.RopeId != f.RopeId);
        Assert.True(await SubmitDiameterAsync(f, other.RopeId, 11.2));

        // A full queue stays readable, and reviewing one edit frees a place.
        Assert.NotEmpty((await f.Service.GetRopeById_IncEditSuggestionsAsync(f.RopeId)).RopeEditSuggestions);
        await f.Service.DeleteRopeEditSuggestionAsync(f.SuggestionId, TestFixture.EditPassword);
        Assert.True(await SubmitDiameterAsync(f, f.RopeId, 11.2));
        Assert.Equal(cap, PendingSubmissions(f));
    }

    [SqlServerFact]
    public async Task Pending_submission_cap_holds_when_edits_arrive_together()
    {
        const int cap = RopeWriteLimits.MaximumPendingSubmissionsPerRope;
        using var f = new SqlFixture();
        SeedPendingSubmissions(f, cap - 2);
        var results = await Task.WhenAll(Enumerable.Range(1, 8).Select(i => Task.Run(async () =>
        {
            try { return await SubmitDiameterAsync(f, f.RopeId, 11 + i / 10d) ? "accepted" : "unchanged"; }
            catch (PendingEditLimitException) { return "full"; }
        })));
        Assert.Equal(2, results.Count(r => r == "accepted"));
        Assert.Equal(6, results.Count(r => r == "full"));
        Assert.Equal(cap, PendingSubmissions(f));
    }

    [SqlServerFact]
    public async Task Http_reports_a_full_pending_queue_without_saving()
    {
        using var f = new SqlFixture();
        SeedPendingSubmissions(f, RopeWriteLimits.MaximumPendingSubmissionsPerRope);
        await using var host = await HttpHost.Start(f);
        var rope = await f.Data.GetRopeByIdAsync(f.RopeId);
        var request = new EditRopeSubmissionRequest { ExpectedVersion = VersionToken.Encode(rope.RowVersion), Values = Values(rope) with { DiameterMm = 11.3 } };
        await Problem(await host.Client.PostAsJsonAsync($"/api/v1/ropes/{f.RopeId}/submissions", request), 409, "pending_edit_limit");
        Assert.Equal(RopeWriteLimits.MaximumPendingSubmissionsPerRope, PendingSubmissions(f));
    }
}
