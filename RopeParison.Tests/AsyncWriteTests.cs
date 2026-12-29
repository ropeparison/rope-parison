using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed class AsyncWriteTests
{
    [Theory]
    [InlineData(typeof(RopeParison.Protocol.Persistence.IRopeDataService))]
    [InlineData(typeof(RopeParison.Protocol.Persistence.IBrandDataService))]
    [InlineData(typeof(RopeParison.Logic.Services.IRopeService))]
    [InlineData(typeof(RopeParison.Logic.Services.IBrandService))]
    public void Database_services_expose_only_cancellable_async_operations(Type service) =>
        Assert.All(service.GetMethods(), method =>
        {
            Assert.True(typeof(Task).IsAssignableFrom(method.ReturnType), method.Name);
            Assert.Equal(typeof(CancellationToken), method.GetParameters().Last().ParameterType);
        });

    [Fact]
    public async Task Async_commands_enforce_validation_authorization_noop_and_cancellation()
    {
        var data = new RecordingRopeDataService();
        var service = TestFixture.Service(data);
        foreach (var password in new[] { null, "", "wrong", TestFixture.VerifyPassword, TestFixture.DeletePassword })
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ApproveRopeEditSuggestionAsync(1, 10, TestFixture.Version, password));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.VerifyRopeAsync(10, TestFixture.Version, TestFixture.EditPassword));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.RemoveRopeAsync(10, TestFixture.Version, TestFixture.EditPassword));
        Assert.Empty(data.Calls);
        var invalid = TestFixture.Rope(); invalid.Diameter = 0;
        await Assert.ThrowsAsync<ValidationException>(() => service.AddRopeAsync(invalid));
        Assert.Null(data.Added);
        Assert.False(await service.SubmitRopeEditSuggestionAsync(TestFixture.Rope(), TestFixture.Rope()));
        Assert.Equal(0, data.SubmissionWrites);
        using var cancel = new CancellationTokenSource(); cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.AddRopeAsync(TestFixture.Rope(), cancel.Token));
        Assert.Null(data.Added);
        data.NameIsUnique = false;
        await Assert.ThrowsAsync<ValidationException>(() => service.AddRopeAsync(TestFixture.Rope()));
        Assert.Null(data.Added);
    }
}

public sealed partial class SqlApprovalTests
{
    [SqlServerFact]
    public async Task Async_commands_use_async_SQL_and_preserve_versions_groups_and_calculations()
    {
        using var f = new SqlFixture();
        f.ReadAudit.Enabled = true; // Any synchronous reader, including name validation, fails immediately.
        var current = await f.Data.GetRopeByIdAsync(f.RopeId);
        var proposal = await f.Data.GetRopeByIdAsync(f.RopeId);
        proposal.Diameter = 11;
        proposal.SheathPercentage = null;
        Assert.True(await f.Service.SubmitRopeEditSuggestionAsync(current, proposal));
        var page = await f.Service.GetModerationPageAsync(new() { Take = 1 }, TestFixture.EditPassword);
        var group = page.Items.Single().RopeEditSuggestions.First(s => s.SubmissionId != null);
        await f.Service.ApproveSubmissionAsync(group.RopeEditSuggestionId, current.RowVersion, TestFixture.EditPassword);
        var approved = await f.Data.GetRopeByIdAsync(f.RopeId);
        Assert.Equal(11, approved.Diameter);
        Assert.Null(approved.RopeCalculatedParameterSet.SheathArea);
        Assert.False(current.RowVersion.SequenceEqual(approved.RowVersion));
        await Assert.ThrowsAsync<RopeConflictException>(() => f.Service.VerifyRopeAsync(f.RopeId, current.RowVersion, TestFixture.VerifyPassword));
        await f.Service.DeleteRopeEditSuggestionAsync(f.SuggestionId, TestFixture.EditPassword);
        await f.Service.VerifyRopeAsync(f.RopeId, approved.RowVersion, TestFixture.VerifyPassword);
        var updated = await f.Data.GetRopeByIdAsync(f.RopeId);
        updated.MassPerUnitLength = 61;
        await f.Service.UpdateRopeAsync(updated, TestFixture.EditPassword);
        Assert.Equal(61, (await f.Data.GetRopeByIdAsync(f.RopeId)).MassPerUnitLength);
        var added = TestFixture.Rope(); added.RopeId = 0; added.Name = "Async new rope";
        await f.Service.AddRopeAsync(added);
        var all = await f.Data.GetRopes_AllAsync();
        Assert.Equal(2, all.Count);
        await f.Service.RemoveRopeAsync(f.RopeId, updated.RowVersion, TestFixture.DeletePassword);
        Assert.Single(await f.Data.GetRopes_AllAsync());
        Assert.Equal(0, f.ReadAudit.SyncReads);
        Assert.True(f.ReadAudit.AsyncReads > 0);
    }

    [SqlServerFact]
    public async Task Async_approval_failure_after_SQL_writes_rolls_back_every_record()
    {
        using var f = new SqlFixture();
        f.Failure.Enabled = true;
        await Assert.ThrowsAsync<InjectedFailure>(() => f.Service.ApproveRopeEditSuggestionAsync(f.SuggestionId, f.RopeId, f.Version, TestFixture.EditPassword));
        f.Failure.Enabled = false;
        f.AssertUnchanged();
    }

    [SqlServerFact]
    public async Task Async_approval_cancellation_between_save_and_commit_rolls_back()
    {
        using var f = new SqlFixture();
        using var cancellation = new CancellationTokenSource();
        f.Failure.CancelAfterSave = cancellation;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Service.ApproveRopeEditSuggestionAsync(f.SuggestionId, f.RopeId, f.Version, TestFixture.EditPassword, cancellation.Token));
        f.Failure.CancelAfterSave = null;
        f.AssertUnchanged();
        // Locks are released by async disposal; a subsequent approval can succeed.
        await f.Service.ApproveRopeEditSuggestionAsync(f.SuggestionId, f.RopeId, f.Version, TestFixture.EditPassword);
        Assert.Equal(12, (await f.Data.GetRopeByIdAsync(f.RopeId)).Diameter);
    }

    [SqlServerFact]
    public async Task Async_group_submission_cancelled_before_commit_leaves_no_partial_group()
    {
        using var f = new SqlFixture();
        var current = await f.Data.GetRopeByIdAsync(f.RopeId);
        var proposal = await f.Data.GetRopeByIdAsync(f.RopeId);
        proposal.Diameter = 11; proposal.MassPerUnitLength = 61;
        using var cancellation = new CancellationTokenSource();
        f.Failure.CancelAfterSave = cancellation;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Service.SubmitRopeEditSuggestionAsync(current, proposal, cancellation.Token));
        f.Failure.CancelAfterSave = null;
        f.AssertUnchanged();
    }
}
