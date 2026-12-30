namespace RopeParison.Protocol.Persistence;

/// <summary>Application persistence operations; implementations own query limits and atomic writes.</summary>
public interface IRopeDataService
{
    //Gets
    Task<List<RopeDto>> GetRopes_AllAsync(CancellationToken cancellationToken = default);
    Task<List<RopeDto>> GetRopes_All_IncEditSuggestionsAsync(CancellationToken cancellationToken = default);
    Task<List<RopeDto>> GetRopes_VerifiedAsync(bool verified, CancellationToken cancellationToken = default);
    Task<List<RopeDto>> GetRopes_WithEditSuggestionsAsync(CancellationToken cancellationToken = default);
    Task<List<RopeDto>> GetRopes_FilteredAAsync(RopeFilterADto filter, CancellationToken cancellationToken = default);
    Task<List<RopeDto>> GetRopes_FilteredBAsync(RopeFilterDto filter, CancellationToken cancellationToken = default);
    Task<RopeDto> GetRopeByIdAsync(int ropeId, CancellationToken cancellationToken = default);
    Task<RopeDto> GetRopeById_IncEditSuggestionsAsync(int ropeId, CancellationToken cancellationToken = default);

    Task<RopePageDto> GetRopesPageAsync(RopeFilterADto filter, RopeTableQuery page, CancellationToken cancellationToken = default);
    Task<RopePageDto> GetRopesPageAsync(RopeFilterDto filter, RopeTableQuery page, CancellationToken cancellationToken = default);
    Task<List<object?>> GetRopeColumnValuesAsync(RopeFilterADto filter, RopeTableQuery page, string field, CancellationToken cancellationToken = default);
    Task<List<RopeOptionDto>> GetRopeOptionsAsync(RopeLookupMode mode, CancellationToken cancellationToken = default);

    Task<RopePageDto> GetModerationPageAsync(RopeTableQuery page, CancellationToken cancellationToken = default);
    Task<RopeHistoryPageDto> GetHistoryAsync(int skip, int take, CancellationToken cancellationToken = default);
    Task<int> GetSubmissionRopeIdAsync(int submissionId, CancellationToken cancellationToken = default);

    // Commands used by HTTP and Blazor. Preparation stays inside approval's transaction.
    Task AddRopeAsync(RopeDto rope, CancellationToken cancellationToken = default);
    Task UpdateRopeAsync(RopeDto rope, CancellationToken cancellationToken = default);
    Task AddRopeEditSuggestionsAsync(int ropeId, byte[] expectedVersion, IReadOnlyList<RopeEditSuggestionDto> suggestions, CancellationToken cancellationToken = default);
    Task ImplementRopeEditSuggestionAsync(int suggestionId, int expectedRopeId, byte[] expectedVersion, Func<RopeDto, CancellationToken, Task> prepareForWrite, CancellationToken cancellationToken = default);
    Task DeleteRopeEditSuggestionAsync(int suggestionId, CancellationToken cancellationToken = default);
    Task RemoveRopeAsync(int ropeId, byte[] expectedVersion, CancellationToken cancellationToken = default);
    Task VerifyRopeAsync(int ropeId, byte[] expectedVersion, CancellationToken cancellationToken = default);
    Task<bool> IsRopeNameUniqueAsync(int ropeId, string name, CancellationToken cancellationToken = default);
}
