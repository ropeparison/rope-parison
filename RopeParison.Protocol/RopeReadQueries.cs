namespace RopeParison.Protocol;

public static class RopeReadLimits
{
    public const int MaximumPageSize = 200;
    public const int MaximumSeriesRows = 5000;
    public const int MaximumChoiceRows = 5000;
    public const int MaximumSubmissionChanges = 5000;
}

public sealed class RopeReadLimitException : InvalidOperationException
{
    public RopeReadLimitException() : base("Too many ropes match this selection. Narrow the filters; no partial results have been displayed.") { }
    private RopeReadLimitException(string message) : base(message) { }

    public static RopeReadLimitException PendingEdits() => new(
        $"More than {RopeReadLimits.MaximumSubmissionChanges:N0} pending changes match this selection, so they cannot be loaded. No partial list has been displayed. Choose another rope, or ask the site administrator to clear the backlog.");
}

public sealed record RopePageDto(List<RopeDto> Items, int TotalCount);
public sealed record RopeOptionDto(int RopeId, string? Name);
public enum RopeLookupMode { All, Verified, Unverified, WithSuggestions }
public sealed record RopeSort(string Field, bool Descending = false);

// Neutral read descriptors: no Syncfusion, Razor or EF dependency.
public sealed class RopeColumnFilter
{
    public string? Field { get; init; }
    public string Operator { get; init; } = "equal";
    public string? Value { get; init; }
    public bool IgnoreCase { get; init; } = true;
    public string Condition { get; init; } = "and";
    public List<RopeColumnFilter>? Children { get; init; }
}

public sealed class RopeTableQuery
{
    public int Skip { get; init; }
    public int Take { get; init; } = 50;
    public List<RopeSort> Sorts { get; init; } = new();
    public List<RopeColumnFilter> Filters { get; init; } = new();

    public void Validate()
    {
        if (Skip < 0 || Take < 1 || Take > RopeReadLimits.MaximumPageSize)
            throw new ArgumentOutOfRangeException(nameof(Take), $"Pages must contain 1–{RopeReadLimits.MaximumPageSize} rows and use a nonnegative offset.");
        if (Sorts == null || Filters == null || Sorts.Count > 8 || Filters.Count > 64)
            throw new ArgumentException("Invalid table query.");
    }
}
