using RopeParison.Protocol.Persistence;
using Microsoft.Extensions.Configuration;
using RopeParison.Logic.Services;
using RopeParison.Protocol;

namespace RopeParison.Tests;

internal static class TestFixture
{
    public static RopeService Service(RecordingRopeDataService data) =>
        new(data, new CategoryService(), Passwords());

    public const string EditPassword = "test-edit-only";
    public static byte[] Version => new byte[8];
    public const string VerifyPassword = "test-verify-only";
    public const string DeletePassword = "test-delete-only";

    public static IPasswordService Passwords()
    {
        var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Security:Password:ApproveEdit"] = EditPassword,
                ["Security:Password:Verify"] = VerifyPassword,
                ["Security:Password:Delete"] = DeletePassword
            }).Build();
        return new PasswordService(new RopeParison.Security.Services.PasswordSecurityServiceSettingsBased(configuration));
    }

    public static RopeDto Rope() => new()
    {
        RopeId = 10, RowVersion = Version, Name = "Test rope", Brand = new() { BrandId = 1, Name = "Test brand" },
        Category = Category.Single.ToDto(), Diameter = 10, MassPerUnitLength = 60,
        SheathPercentage = 36, ImpactForce80kgOneStrand = 8,
        StaticElongation80kgOneStrand = 8, DynamicElongation80kgOneStrand = 30,
        DropsBeforeBreak80kgOneStrand = 6
    };
}

// Only the persistence boundary is substituted. Calculations, category rules and
// FluentValidation execute production code. Unexpected reads fail immediately.
internal sealed class RecordingRopeDataService : IRopeDataService
{
    public bool NameIsUnique { get; set; } = true;
    public RopeDto? RopeAfterApproval { get; set; }
    public Action<int>? OnImplement { get; set; }
    public RopeDto? Added { get; private set; }
    public RopeDto? Updated { get; private set; }
    public List<(int RopeId, RopeEditSuggestionDto Suggestion)> Suggestions { get; } = new();
    public List<string> Calls { get; } = new();
    public Task<bool> IsRopeNameUniqueAsync(int id, string name, CancellationToken cancellationToken = default) { cancellationToken.ThrowIfCancellationRequested(); return Task.FromResult(NameIsUnique); }
    public Task AddRopeAsync(RopeDto rope, CancellationToken cancellationToken = default) { cancellationToken.ThrowIfCancellationRequested(); AddRope(rope); return Task.CompletedTask; }
    public Task UpdateRopeAsync(RopeDto rope, CancellationToken cancellationToken = default) { cancellationToken.ThrowIfCancellationRequested(); UpdateRope(rope); return Task.CompletedTask; }
    public Task AddRopeEditSuggestionsAsync(int id, byte[] version, IReadOnlyList<RopeEditSuggestionDto> suggestions, CancellationToken cancellationToken = default) { cancellationToken.ThrowIfCancellationRequested(); AddRopeEditSuggestions(id, version, suggestions); return Task.CompletedTask; }
    public async Task ImplementRopeEditSuggestionAsync(int id, int expectedRopeId, byte[] version, Func<RopeDto, CancellationToken, Task> prepare, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested(); Calls.Add($"Implement:{id}"); OnImplement?.Invoke(id);
        if (RopeAfterApproval == null || RopeAfterApproval.RopeId != expectedRopeId) throw new InvalidOperationException("Missing or mismatched rope.");
        await prepare(RopeAfterApproval, cancellationToken); Updated = RopeAfterApproval;
    }
    public Task DeleteRopeEditSuggestionAsync(int id, CancellationToken cancellationToken = default) { cancellationToken.ThrowIfCancellationRequested(); DeleteRopeEditSuggestion(id); return Task.CompletedTask; }
    public Task RemoveRopeAsync(int id, byte[] version, CancellationToken cancellationToken = default) { cancellationToken.ThrowIfCancellationRequested(); RemoveRope(id, version); return Task.CompletedTask; }
    public Task VerifyRopeAsync(int id, byte[] version, CancellationToken cancellationToken = default) { cancellationToken.ThrowIfCancellationRequested(); VerifyRope(id, version); return Task.CompletedTask; }
    public bool IsRopeNameUnique(int ropeId, string name) => NameIsUnique;
    public void AddRope(RopeDto rope) => Added = rope;
    public void UpdateRope(RopeDto rope) { Calls.Add($"Update:{rope.RopeId}"); Updated = rope; }
    public int SubmissionWrites { get; private set; }
    public void AddRopeEditSuggestions(int ropeId, byte[] expectedVersion, IReadOnlyList<RopeEditSuggestionDto> suggestions)
    {
        SubmissionWrites++;
        Suggestions.AddRange(suggestions.Select(s => (ropeId, s)));
    }
    public void ImplementRopeEditSuggestion(int id, int expectedRopeId, byte[] expectedVersion, Action<RopeDto> prepareForWrite)
    {
        Calls.Add($"Implement:{id}");
        OnImplement?.Invoke(id);
        if (RopeAfterApproval == null || RopeAfterApproval.RopeId != expectedRopeId)
            throw new InvalidOperationException("Missing or mismatched rope.");
        prepareForWrite(RopeAfterApproval);
        Updated = RopeAfterApproval;
    }
    public Task<RopeDto> GetRopeByIdAsync(int id, CancellationToken cancellationToken = default) { Calls.Add($"Get:{id}"); return Task.FromResult(RopeAfterApproval!); }
    public Task<List<RopeDto>> GetRopes_AllAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<List<RopeDto>> GetRopes_All_IncEditSuggestionsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<List<RopeDto>> GetRopes_VerifiedAsync(bool verified, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<List<RopeDto>> GetRopes_WithEditSuggestionsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<List<RopeDto>> GetRopes_FilteredAAsync(RopeFilterADto filter, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<List<RopeDto>> GetRopes_FilteredBAsync(RopeFilterDto filter, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<RopeDto> GetRopeById_IncEditSuggestionsAsync(int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<RopePageDto> GetRopesPageAsync(RopeFilterADto filter, RopeTableQuery page, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<RopePageDto> GetRopesPageAsync(RopeFilterDto filter, RopeTableQuery page, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<List<object?>> GetRopeColumnValuesAsync(RopeFilterADto filter, RopeTableQuery page, string field, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<List<RopeOptionDto>> GetRopeOptionsAsync(RopeLookupMode mode, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<RopePageDto> GetModerationPageAsync(RopeTableQuery page, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<int> GetSubmissionRopeIdAsync(int submissionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public void DeleteRopeEditSuggestion(int id) => Calls.Add($"DeleteSuggestion:{id}");
    public void RemoveRope(int id, byte[] expectedVersion) => Calls.Add($"Remove:{id}");
    public void VerifyRope(int id, byte[] expectedVersion) => Calls.Add($"Verify:{id}");
}
