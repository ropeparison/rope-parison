using RopeParison.Data.Model;
using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed partial class SqlApprovalTests
{
    private const int ChangesPerGroup = 4;

    // Fills one rope to exactly the requested number of changes, including the fixture's legacy row.
    private static void SeedPendingChanges(SqlFixture fixture, int ropeId, int total)
    {
        using var db = fixture.CreateDbContext();
        var existing = db.RopeEditSuggestions.Count(s => s.RopeId == ropeId);
        var fields = new[] { RopeProperty.Diameter, RopeProperty.MassPerUnitLength, RopeProperty.SheathPercentage, RopeProperty.SheathSlippage };
        var submission = Guid.Empty;
        for (var i = 0; i < total - existing; i++)
        {
            if (i % ChangesPerGroup == 0) submission = Guid.NewGuid();
            db.RopeEditSuggestions.Add(new RopeEditSuggestion
            {
                RopeId = ropeId, SubmissionId = submission, RopeProperty = fields[i % ChangesPerGroup],
                Diameter = 11, MassPerUnitLength = 61, SheathPercentage = 40, SheathSlippage = 1
            });
        }
        db.SaveChanges();
    }

    private static Dictionary<string, Func<Task>> PendingEditReads(SqlFixture f, CancellationToken token = default) => new()
    {
        ["selected rope"] = () => f.Data.GetRopeById_IncEditSuggestionsAsync(f.RopeId, token),
        ["all ropes"] = () => f.Data.GetRopes_All_IncEditSuggestionsAsync(token),
        ["ropes with edits"] = () => f.Data.GetRopes_WithEditSuggestionsAsync(token)
    };

    [SqlServerFact]
    public async Task Pending_edits_at_the_limit_load_completely_with_whole_groups()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 1);
        SeedPendingChanges(f, f.RopeId, RopeReadLimits.MaximumSubmissionChanges);
        f.ReadAudit.Enabled = true;
        var selected = await f.Service.GetRopeById_IncEditSuggestionsAsync(f.RopeId);
        var all = await f.Service.GetRopes_All_IncEditSuggestionsAsync();
        var pending = await f.Service.GetRopes_WithEditSuggestionsAsync();
        Assert.Equal(2, all.Count);
        Assert.Empty(all.Single(r => r.RopeId != f.RopeId).RopeEditSuggestions);
        foreach (var rope in new[] { selected, all.Single(r => r.RopeId == f.RopeId), Assert.Single(pending) })
        {
            Assert.Equal(RopeReadLimits.MaximumSubmissionChanges, rope.RopeEditSuggestions.Count);
            Assert.Equal(f.SuggestionId, Assert.Single(rope.RopeEditSuggestions, s => s.SubmissionId == null).RopeEditSuggestionId);
            // 4,999 grouped rows: every seeded group is whole except the deliberately short last one.
            var sizes = rope.RopeEditSuggestions.Where(s => s.SubmissionId != null).GroupBy(s => s.SubmissionId).Select(g => g.Count()).ToList();
            Assert.Equal(1250, sizes.Count);
            Assert.Equal(3, Assert.Single(sizes, size => size != ChangesPerGroup));
        }
        Assert.Equal(0, f.ReadAudit.SyncReads);
        Assert.Equal(0, f.ReadAudit.TrackedCount);
    }

    [SqlServerFact]
    public async Task Pending_edits_over_the_limit_are_rejected_before_any_change_is_loaded()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 1);
        SeedPendingChanges(f, f.RopeId, RopeReadLimits.MaximumSubmissionChanges + 1);
        f.ReadAudit.Enabled = true;
        foreach (var (name, read) in PendingEditReads(f))
        {
            var error = await Assert.ThrowsAsync<RopeReadLimitException>(read);
            Assert.True(error.Message.Contains("pending changes") && error.Message.Contains("Choose another rope"), name);
        }
        Assert.DoesNotContain(f.ReadAudit.Sql, sql => sql.Contains("[RopeProperty]"));
        Assert.Equal(0, f.ReadAudit.SyncReads);
        Assert.Equal(0, f.ReadAudit.TrackedCount);

        // One oversized backlog must not block the selector, plain reads or other ropes.
        Assert.Equal(f.RopeId, (await f.Data.GetRopeByIdAsync(f.RopeId)).RopeId);
        Assert.Equal(f.RopeId, Assert.Single(await f.Data.GetRopeOptionsAsync(RopeLookupMode.WithSuggestions)).RopeId);
        var other = (await f.Data.GetRopes_AllAsync()).Single(r => r.RopeId != f.RopeId);
        Assert.Empty((await f.Data.GetRopeById_IncEditSuggestionsAsync(other.RopeId)).RopeEditSuggestions);
    }

    [SqlServerFact]
    public async Task Pending_edit_reads_stop_when_cancelled_before_or_after_the_count()
    {
        using var f = new SqlFixture();
        f.ReadAudit.Enabled = true;
        using (var before = new CancellationTokenSource())
        {
            before.Cancel();
            foreach (var read in PendingEditReads(f, before.Token).Values)
                await Assert.ThrowsAnyAsync<OperationCanceledException>(read);
            Assert.Equal(0, f.ReadAudit.AsyncReads);
        }
        foreach (var name in PendingEditReads(f).Keys)
        {
            using var during = new CancellationTokenSource();
            f.ReadAudit.OnAsyncRead = sql => { if (sql.Contains("COUNT(*)")) during.Cancel(); };
            await Assert.ThrowsAnyAsync<OperationCanceledException>(PendingEditReads(f, during.Token)[name]);
        }
        Assert.DoesNotContain(f.ReadAudit.Sql, sql => sql.Contains("[RopeProperty]"));
    }

    // The approval deadlocks with the read's shared locks. The read must retry and the approval must survive.
    [SqlServerTheory, InlineData(false), InlineData(true)]
    public async Task Pending_edit_read_stays_consistent_during_a_competing_approval(bool moderationPage)
    {
        using var f = new SqlFixture();
        var id = await SubmitHalfCategoryAsync(f);
        var version = f.Version;
        int expected;
        using (var db = f.CreateDbContext()) expected = db.RopeEditSuggestions.Count();
        Task? approval = null;
        f.ReadAudit.OnAsyncRead = sql =>
        {
            // The parent has been read and stays locked. Give a competing approval time to interleave.
            if (approval != null || !sql.Contains("COUNT(*)") || sql.Contains("[Ropes]")) return;
            approval = Task.Run(() => f.Service.ApproveRopeEditSuggestionAsync(id, f.RopeId, version, TestFixture.EditPassword));
            Thread.Sleep(500);
        };
        f.ReadAudit.Enabled = true;
        var seen = moderationPage
            ? Assert.Single((await f.Data.GetModerationPageAsync(new())).Items)
            : await f.Data.GetRopeById_IncEditSuggestionsAsync(f.RopeId);
        Assert.NotNull(approval);
        await approval;
        // Either complete state is valid; a mixture of the two is not.
        var isBefore = seen.RowVersion.SequenceEqual(version);
        Assert.Equal(isBefore ? Category.Single : Category.Half, seen.Category?.Category);
        Assert.Equal(isBefore ? expected : 1, seen.RopeEditSuggestions.Count);
        var after = await f.Data.GetRopeById_IncEditSuggestionsAsync(f.RopeId);
        Assert.NotEqual(version, after.RowVersion);
        Assert.Equal(Category.Half, after.Category?.Category);
        Assert.Equal(f.SuggestionId, Assert.Single(after.RopeEditSuggestions).RopeEditSuggestionId);
    }
}
