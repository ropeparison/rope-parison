using FluentValidation;
using RopeParison.Logic.Protocol.Validators;
using RopeParison.Protocol;

namespace RopeParison.Logic.Services;

public partial class RopeService
{
    public async Task AddRopeAsync(RopeDto rope, CancellationToken cancellationToken = default)
    {
        await PrepareForWriteAsync(rope, cancellationToken);
        rope.Verified = false;
        await _ropeDataService.AddRopeAsync(rope, cancellationToken);
    }

    public async Task<bool> SubmitRopeEditSuggestionAsync(RopeDto rope, RopeDto proposal, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rope);
        ArgumentNullException.ThrowIfNull(proposal);
        if (rope.RopeId <= 0 || rope.RopeId != proposal.RopeId) throw new InvalidOperationException("The edit must refer to the selected rope.");
        await PrepareForWriteAsync(proposal, cancellationToken);
        var changes = BuildEditChanges(rope, proposal);
        if (changes.Count == 0) return false;
        await _ropeDataService.AddRopeEditSuggestionsAsync(rope.RopeId, rope.RowVersion, changes, cancellationToken);
        return true;
    }

    public Task ApproveRopeEditSuggestionAsync(int suggestionId, int ropeId, byte[] expectedVersion, string? password, CancellationToken cancellationToken = default)
    {
        RequirePassword(password, _passwordService.CheckPassword_Edit);
        return _ropeDataService.ImplementRopeEditSuggestionAsync(suggestionId, ropeId, expectedVersion, PrepareForWriteAsync, cancellationToken);
    }
    public Task DeleteRopeEditSuggestionAsync(int suggestionId, string? password, CancellationToken cancellationToken = default)
    {
        RequirePassword(password, _passwordService.CheckPassword_Edit);
        return _ropeDataService.DeleteRopeEditSuggestionAsync(suggestionId, cancellationToken);
    }
    public async Task UpdateRopeAsync(RopeDto rope, string? password, CancellationToken cancellationToken = default)
    {
        RequirePassword(password, _passwordService.CheckPassword_Edit);
        await PrepareForWriteAsync(rope, cancellationToken);
        await _ropeDataService.UpdateRopeAsync(rope, cancellationToken);
    }
    public Task RemoveRopeAsync(int ropeId, byte[] expectedVersion, string? password, CancellationToken cancellationToken = default)
    {
        RequirePassword(password, _passwordService.CheckPassword_Delete);
        return _ropeDataService.RemoveRopeAsync(ropeId, expectedVersion, cancellationToken);
    }
    public Task VerifyRopeAsync(int ropeId, byte[] expectedVersion, string? password, CancellationToken cancellationToken = default)
    {
        RequirePassword(password, _passwordService.CheckPassword_Verify);
        return _ropeDataService.VerifyRopeAsync(ropeId, expectedVersion, cancellationToken);
    }
    public Task<bool> IsRopeNameUniqueAsync(int ropeId, string name, CancellationToken cancellationToken = default) => _ropeDataService.IsRopeNameUniqueAsync(ropeId, name, cancellationToken);

    private async Task PrepareForWriteAsync(RopeDto rope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rope);
        cancellationToken.ThrowIfCancellationRequested();
        rope.Name = rope.Name?.Trim();
        await new RopeDtoValidator(this, asynchronousUniqueness: true).ValidateAndThrowAsync(rope, cancellationToken);
        SetRopeValuesNullBasedOnCategory(rope);
        UpdateRopeCalculatedParameterSet(rope);
    }
}
