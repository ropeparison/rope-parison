using Microsoft.Extensions.Configuration;
using RopeParison.Logic.Services;
using RopeParison.Security.Services;
using Xunit;

namespace RopeParison.Tests;

public class AuthorizationTests
{
    private static string RequiredPassword(string operation) => operation switch
    {
        "Verify" => TestFixture.VerifyPassword,
        "Remove" => TestFixture.DeletePassword,
        _ => TestFixture.EditPassword
    };

    public static IEnumerable<object?[]> DeniedCases()
    {
        foreach (var operation in new[] { "Verify", "Remove", "Update", "Approve", "Reject", "History" })
        foreach (var password in new[] { null, "", " ", "wrong", TestFixture.EditPassword, TestFixture.VerifyPassword, TestFixture.DeletePassword })
            if (password != RequiredPassword(operation)) yield return new object?[] { operation, password };
    }

    private static Task Invoke(IRopeService service, string operation, string? password) => operation switch
    {
        "Verify" => service.VerifyRopeAsync(10, TestFixture.Version, password),
        "Remove" => service.RemoveRopeAsync(10, TestFixture.Version, password),
        "Update" => service.UpdateRopeAsync(TestFixture.Rope(), password),
        "Approve" => service.ApproveRopeEditSuggestionAsync(83, 10, TestFixture.Version, password),
        "Reject" => service.DeleteRopeEditSuggestionAsync(83, password),
        "History" => service.GetHistoryAsync(0, 50, password),
        _ => throw new ArgumentException(nameof(operation))
    };

    [Theory, MemberData(nameof(DeniedCases))]
    public async Task Protected_commands_reject_missing_wrong_and_other_operation_passwords_before_persistence(string operation, string? password)
    {
        var data = new RecordingRopeDataService { RopeAfterApproval = TestFixture.Rope() };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Invoke(TestFixture.Service(data), operation, password));
        Assert.Empty(data.Calls);
        Assert.Null(data.Added);
        Assert.Null(data.Updated);
        Assert.Empty(data.Suggestions);
    }

    [Theory]
    [InlineData("Verify", "Verify:10")]
    [InlineData("Remove", "Remove:10")]
    [InlineData("Update", "Update:10")]
    [InlineData("Approve", "Implement:83")]
    [InlineData("Reject", "DeleteSuggestion:83")]
    [InlineData("History", "History:0:50")]
    public async Task Correct_operation_password_allows_the_command(string operation, string expectedCall)
    {
        var data = new RecordingRopeDataService { RopeAfterApproval = TestFixture.Rope() };
        await Invoke(TestFixture.Service(data), operation, RequiredPassword(operation));
        Assert.Equal(expectedCall, Assert.Single(data.Calls));
    }

    [Fact]
    public async Task Unconfigured_passwords_deny_commands_but_do_not_block_public_submissions()
    {
        var data = new RecordingRopeDataService();
        var passwords = new PasswordService(new PasswordSecurityServiceSettingsBased(new ConfigurationBuilder().Build()));
        var service = new RopeService(data, new CategoryService(), passwords);
        foreach (var operation in new[] { "Verify", "Remove", "Update", "Approve", "Reject", "History" })
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Invoke(service, operation, "anything"));
        Assert.Empty(data.Calls);
        await service.AddRopeAsync(TestFixture.Rope());
        Assert.NotNull(data.Added);
        Assert.False(data.Added.Verified);
        var original = TestFixture.Rope();
        var edit = TestFixture.Rope();
        edit.Diameter = 11;
        await service.SubmitRopeEditSuggestionAsync(original, edit);
        Assert.Single(data.Suggestions);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData(" ", " ")]
    [InlineData("anything", null)]
    [InlineData(null, "configured")]
    [InlineData("WRONG", "configured")]
    public void Password_comparison_fails_closed(string? supplied, string? configured)
        => Assert.False(PasswordSecurityService.CheckMatch(supplied, configured));
}
