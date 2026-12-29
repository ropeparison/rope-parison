namespace RopeParison.Protocol.Http.V1;

public sealed record ApiMetadataResponse(string Version, int MaximumPageSize, int MaximumSeriesRows,
    int MaximumChoiceRows, IReadOnlyList<CategoryMetadataResponse> Categories, IReadOnlyList<FieldMetadataResponse> Fields,
    IReadOnlyList<string> SortFields, int MaximumSelectionIds, int MaximumSubmissionChanges);
public sealed record CategoryMetadataResponse(ApiCategory Code, string Label, IReadOnlyList<string> ApplicableFields);
public sealed record FieldMetadataResponse(string Field, string Label, string? Unit, string ValueType,
    bool Nullable, bool ReadOnly, bool Required, IReadOnlyList<ApiCategory> RequiredFor);

public static class V1Limits
{
    public const int MaximumSelectionIds = 500;
    public const int MaximumSubmissionChanges = RopeReadLimits.MaximumSubmissionChanges;
}
