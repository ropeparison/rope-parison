using Microsoft.EntityFrameworkCore;
using RopeParison.Data.Model;
using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed partial class SqlApprovalTests
{
    private static async Task<IReadOnlyList<RopeHistoryEntryDto>> History(SqlFixture f) =>
        (await f.Service.GetHistoryAsync(0, 200, TestFixture.EditPassword)).Items;

    private static async Task<Guid> SubmitAsync(SqlFixture f, Action<RopeDto> edit)
    {
        var rope = await f.Data.GetRopeByIdAsync(f.RopeId);
        var proposal = await f.Data.GetRopeByIdAsync(f.RopeId);
        edit(proposal);
        Assert.True(await f.Service.SubmitRopeEditSuggestionAsync(rope, proposal));
        return (await History(f))[0].SubmissionId!.Value;
    }

    private static int Anchor(SqlFixture f, Guid submission)
    {
        using var db = f.CreateDbContext();
        return db.RopeEditSuggestions.Where(s => s.SubmissionId == submission).Min(s => s.RopeEditSuggestionId);
    }

    [SqlServerFact]
    public async Task History_keeps_what_was_submitted_and_decided_after_the_edit_and_rope_are_gone()
    {
        using var f = new SqlFixture();
        int brandId;
        using (var db = f.CreateDbContext())
        {
            var brand = new Brand { Name = "Other brand" };
            db.Brands.Add(brand);
            db.SaveChanges();
            brandId = brand.BrandId;
        }

        var added = Assert.Single(await History(f));
        Assert.Equal((RopeHistoryAction.RopeAdded, f.RopeId, "Test rope"), (added.Action, added.RopeId, added.RopeName));
        Assert.Contains(new RopeHistoryChange(RopeProperty.Brand, null, "Test brand"), added.Changes);
        Assert.Contains(new RopeHistoryChange(RopeProperty.Diameter, null, "10"), added.Changes);
        Assert.InRange(added.OccurredAtUtc, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(5));

        // Approving records the rope's real changes, including a measurement the new category cleared.
        var approved = await SubmitAsync(f, r =>
        {
            r.Brand = new() { BrandId = brandId };
            r.Category = Category.Half.ToDto();
            r.Diameter = 8.5;
            r.ImpactForce55kgOneStrand = 6;
            r.DynamicElongation55kgOneStrand = 30;
            r.DropsBeforeBreak55kgOneStrand = 7;
        });
        var submitted = (await History(f))[0];
        Assert.Equal(RopeHistoryAction.EditSubmitted, submitted.Action);
        Assert.Contains(new RopeHistoryChange(RopeProperty.Brand, "Test brand", "Other brand"), submitted.Changes);
        Assert.Contains(new RopeHistoryChange(RopeProperty.Category, "Single", "Half"), submitted.Changes);
        Assert.Contains(new RopeHistoryChange(RopeProperty.Diameter, "10", "8.5"), submitted.Changes);
        await f.Service.ApproveSubmissionAsync(Anchor(f, approved), f.Version, TestFixture.EditPassword);
        var decision = (await History(f))[0];
        Assert.Equal((RopeHistoryAction.EditApproved, approved), (decision.Action, decision.SubmissionId!.Value));
        Assert.Contains(new RopeHistoryChange(RopeProperty.DropsBeforeBreak80kgOneStrand, "6", null), decision.Changes);
        Assert.Equal(submitted.Changes, decision.Changes);

        var rejected = await SubmitAsync(f, r => r.Name = "Renamed");
        await f.Service.DeleteRopeEditSuggestionAsync(Anchor(f, rejected), TestFixture.EditPassword);
        decision = (await History(f))[0];
        Assert.Equal((RopeHistoryAction.EditRejected, rejected), (decision.Action, decision.SubmissionId!.Value));
        Assert.Equal(new RopeHistoryChange(RopeProperty.Name, "Test rope", "Renamed"), Assert.Single(decision.Changes));

        // Deleting the rope closes its waiting edits: the old ungrouped one and a new one.
        var waiting = await SubmitAsync(f, r => r.MassPerUnitLength = 61.5);
        await f.Service.VerifyRopeAsync(f.RopeId, f.Version, TestFixture.VerifyPassword);
        await f.Service.RemoveRopeAsync(f.RopeId, f.Version, TestFixture.DeletePassword);
        var entries = await History(f);
        Assert.Equal([RopeHistoryAction.RopeDeleted, RopeHistoryAction.EditDiscarded, RopeHistoryAction.EditDiscarded,
            RopeHistoryAction.RopeVerified, RopeHistoryAction.EditSubmitted, RopeHistoryAction.EditRejected, RopeHistoryAction.EditSubmitted,
            RopeHistoryAction.EditApproved, RopeHistoryAction.EditSubmitted, RopeHistoryAction.RopeAdded], entries.Select(e => e.Action));
        Assert.Contains(new RopeHistoryChange(RopeProperty.Diameter, "8.5", null), entries[0].Changes);
        Assert.Equal([null, waiting], entries.Skip(1).Take(2).Select(e => e.SubmissionId).Order());
        using var check = f.CreateDbContext();
        Assert.Empty(check.Ropes);
        Assert.Empty(check.RopeEditSuggestions);

        var page = await f.Service.GetHistoryAsync(9, 5, TestFixture.EditPassword);
        Assert.Equal((10, added.Id), (page.TotalCount, Assert.Single(page.Items).Id));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => f.Service.GetHistoryAsync(0, 201, TestFixture.EditPassword));
    }

    [SqlServerFact]
    public async Task A_failed_change_leaves_no_history()
    {
        using var f = new SqlFixture();
        f.Failure.Enabled = true;
        var rope = await f.Data.GetRopeByIdAsync(f.RopeId);
        var proposal = await f.Data.GetRopeByIdAsync(f.RopeId);
        proposal.Diameter = 11;
        var another = TestFixture.Rope();
        another.RopeId = 0;
        another.Name = "Another rope";
        another.Brand = rope.Brand;
        foreach (var write in new Func<Task>[]
        {
            () => f.Service.AddRopeAsync(another),
            () => f.Service.SubmitRopeEditSuggestionAsync(rope, proposal),
            () => f.Service.ApproveRopeEditSuggestionAsync(f.SuggestionId, f.RopeId, f.Version, TestFixture.EditPassword),
            () => f.Service.DeleteRopeEditSuggestionAsync(f.SuggestionId, TestFixture.EditPassword)
        }) await Assert.ThrowsAsync<InjectedFailure>(write);
        f.Failure.Enabled = false;
        f.AssertUnchanged();
        Assert.Equal(RopeHistoryAction.RopeAdded, Assert.Single(await History(f)).Action);
        // A stale moderator decision is refused before anything is recorded.
        await Assert.ThrowsAsync<RopeConflictException>(() => f.Service.RemoveRopeAsync(f.RopeId, new byte[8], TestFixture.DeletePassword));
        Assert.Single(await History(f));
    }
}
