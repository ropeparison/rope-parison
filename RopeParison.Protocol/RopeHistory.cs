namespace RopeParison.Protocol;

// Stored by name, so renaming a member needs a data migration.
public enum RopeHistoryAction
{
    RopeAdded,
    RopeVerified,
    RopeUpdated,
    RopeDeleted,
    EditSubmitted,
    EditApproved,
    EditRejected,
    EditDiscarded // Still pending when its rope was deleted.
}

/// <summary>Values are readable text: brand and category names, and numbers with a decimal point.</summary>
public sealed record RopeHistoryChange(RopeProperty Field, string? From, string? To);

public sealed record RopeHistoryEntryDto(long Id, DateTime OccurredAtUtc, RopeHistoryAction Action, int RopeId,
    string RopeName, Guid? SubmissionId, IReadOnlyList<RopeHistoryChange> Changes);

public sealed record RopeHistoryPageDto(IReadOnlyList<RopeHistoryEntryDto> Items, int TotalCount);
