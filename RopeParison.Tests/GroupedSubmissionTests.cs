using Microsoft.EntityFrameworkCore;
using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed class GroupedSubmissionTests
{
    [Fact]
    public async Task Multiple_changes_use_one_persistence_call()
    {
        var data = new RecordingRopeDataService();
        var original = TestFixture.Rope();
        var edited = TestFixture.Rope();
        edited.Diameter = 11;
        edited.MassPerUnitLength = 65;
        await TestFixture.Service(data).SubmitRopeEditSuggestionAsync(original, edited);
        Assert.Equal(1, data.SubmissionWrites);
        Assert.Equal(2, data.Suggestions.Count);
    }

    [Fact]
    public async Task Unchanged_edit_does_not_create_a_submission()
    {
        var data = new RecordingRopeDataService();
        await TestFixture.Service(data).SubmitRopeEditSuggestionAsync(TestFixture.Rope(), TestFixture.Rope());
        Assert.Equal(0, data.SubmissionWrites);
    }
}

public sealed partial class SqlApprovalTests
{
    private static async Task<int> SubmitHalfCategoryAsync(SqlFixture fixture)
    {
        var original = (await fixture.Data.GetRopeByIdAsync(fixture.RopeId));
        var edited = (await fixture.Data.GetRopeByIdAsync(fixture.RopeId));
        edited.Category = Category.Half.ToDto();
        edited.ImpactForce55kgOneStrand = 6;
        edited.DynamicElongation55kgOneStrand = 30;
        edited.DropsBeforeBreak55kgOneStrand = 6;
        await fixture.Service.SubmitRopeEditSuggestionAsync(original, edited);
        using var db = fixture.CreateDbContext();
        var group = db.RopeEditSuggestions.Where(s => s.SubmissionId != null).ToList();
        Assert.True(group.Count > 1);
        Assert.Single(group.Select(s => s.SubmissionId).Distinct());
        return group.First(s => s.RopeProperty == RopeProperty.Category).RopeEditSuggestionId;
    }

    [SqlServerFact]
    public async Task Category_and_required_measurements_are_approved_together()
    {
        using var f = new SqlFixture();
        var id = await SubmitHalfCategoryAsync(f);
        var dto = (await f.Data.GetRopeById_IncEditSuggestionsAsync(f.RopeId));
        Assert.Contains(dto.RopeEditSuggestions, s => s.SubmissionId.HasValue);
        await f.Service.ApproveRopeEditSuggestionAsync(id, f.RopeId, f.Version, TestFixture.EditPassword);
        using var db = f.CreateDbContext();
        var rope = db.Ropes.Single();
        Assert.Equal(Category.Half, rope.Category);
        Assert.Equal(6, rope.ImpactForce55kgOneStrand);
        Assert.Equal(30, rope.DynamicElongation55kgOneStrand);
        Assert.Equal(6, rope.DropsBeforeBreak55kgOneStrand);
        Assert.Null(rope.ImpactForce80kgOneStrand);
        Assert.Null(rope.DropsBeforeBreak80kgOneStrand);
        Assert.Equal(f.SuggestionId, Assert.Single(db.RopeEditSuggestions).RopeEditSuggestionId);
    }

    [SqlServerFact]
    public async Task Failure_during_submission_rolls_back_every_field()
    {
        using var f = new SqlFixture();
        f.Failure.Enabled = true;
        await Assert.ThrowsAsync<InjectedFailure>(() => SubmitHalfCategoryAsync(f));
        f.AssertUnchanged();
    }

    [SqlServerFact]
    public async Task Failure_during_group_approval_preserves_entire_submission()
    {
        using var f = new SqlFixture();
        var id = await SubmitHalfCategoryAsync(f);
        using var before = f.CreateDbContext();
        var count = before.RopeEditSuggestions.Count();
        f.Failure.Enabled = true;
        await Assert.ThrowsAsync<InjectedFailure>(() => f.Service.ApproveRopeEditSuggestionAsync(id, f.RopeId, f.Version, TestFixture.EditPassword));
        using var db = f.CreateDbContext();
        Assert.Equal(count, db.RopeEditSuggestions.Count());
        Assert.Equal(Category.Single, db.Ropes.Single().Category);
    }

    [SqlServerFact]
    public async Task Rejecting_group_preserves_other_submissions_and_legacy_rows()
    {
        using var f = new SqlFixture();
        var id = await SubmitHalfCategoryAsync(f);
        var original = (await f.Data.GetRopeByIdAsync(f.RopeId));
        var edit = (await f.Data.GetRopeByIdAsync(f.RopeId));
        edit.Diameter = 11;
        await f.Service.SubmitRopeEditSuggestionAsync(original, edit);
        await f.Service.DeleteRopeEditSuggestionAsync(id, TestFixture.EditPassword);
        using var db = f.CreateDbContext();
        Assert.Equal(2, db.RopeEditSuggestions.Count());
        Assert.Single(db.RopeEditSuggestions.Where(s => s.SubmissionId != null));
        Assert.Equal(Category.Single, db.Ropes.Single().Category);
        Assert.Equal(10, db.Ropes.Single().Diameter);
    }

    [SqlServerFact]
    public async Task Invalid_group_cannot_be_partially_approved()
    {
        using var f = new SqlFixture();
        var id = await SubmitHalfCategoryAsync(f);
        using var db = f.CreateDbContext();
        var invalid = db.RopeEditSuggestions.Single(s => s.RopeProperty == RopeProperty.DropsBeforeBreak55kgOneStrand);
        invalid.DropsBeforeBreak55kgOneStrand = 0;
        db.SaveChanges();
        var count = db.RopeEditSuggestions.Count();
        await Assert.ThrowsAsync<FluentValidation.ValidationException>(() => f.Service.ApproveRopeEditSuggestionAsync(id, f.RopeId, f.Version, TestFixture.EditPassword));
        Assert.Equal(count, db.RopeEditSuggestions.Count());
        Assert.Equal(Category.Single, db.Ropes.Single().Category);
    }

    [SqlServerFact]
    public async Task Stale_submission_is_rejected_without_saving_any_fields()
    {
        using var f = new SqlFixture();
        var original = (await f.Data.GetRopeByIdAsync(f.RopeId));
        var edit = (await f.Data.GetRopeByIdAsync(f.RopeId));
        edit.Diameter = 11;
        using (var db = f.CreateDbContext())
        {
            db.Ropes.Single().MassPerUnitLength = 61;
            db.SaveChanges();
        }
        await Assert.ThrowsAsync<RopeConflictException>(() => f.Service.SubmitRopeEditSuggestionAsync(original, edit));
        using var check = f.CreateDbContext();
        Assert.Single(check.RopeEditSuggestions);
    }
}
