using RopeParison.Protocol;
using RopeParison.Protocol.Http.V1;

namespace RopeParison.Logic.Http.V1;

public static class V1Metadata
{
    public static ApiMetadataResponse Create()
    {
        var metadata = new RopePropertyInformationsDto().All;
        var categories = Enum.GetValues<ApiCategory>().Select(code => new CategoryMetadataResponse(code,
            V1Fields.ToInternal(code).ToDto().DisplayName!, Array.AsReadOnly(CategoryRules.GetApplicableMeasurements(V1Fields.ToInternal(code)).Select(V1Fields.ForProperty).ToArray()))).ToArray();
        var fields = V1Fields.InternalPaths.Select(pair =>
        {
            var field = metadata.Single(m => m.LogicalName == pair.Value);
            var calculated = pair.Value.StartsWith("RopeCalculatedParameterSet.");
            var required = pair.Key is "name" or "brand" or "category" or "diameterMm" or "massPerMetreGrams";
            var requiredFor = categories.Where(c => c.ApplicableFields.Contains(pair.Key)).Select(c => c.Code).ToArray();
            // Legacy slippage metadata/form units disagree; do not assert a wire unit.
            var unit = pair.Key == "sheathSlippage" || field.Unit == "" || field.Type == RopePropertyInformationType.Int ? null : field.Unit;
            return new FieldMetadataResponse(pair.Key == "brand" ? "brandId" : pair.Key, field.Name, unit,
                pair.Key == "category" ? "category" : pair.Key == "brand" ? "integer" : field.Type switch { RopePropertyInformationType.String => "string", RopePropertyInformationType.Int => "integer", _ => "number" },
                !required, calculated, required, Array.AsReadOnly(requiredFor));
        }).ToArray();
        return new("v1", RopeReadLimits.MaximumPageSize, RopeReadLimits.MaximumSeriesRows, RopeReadLimits.MaximumChoiceRows,
            Array.AsReadOnly(categories), Array.AsReadOnly(fields), Array.AsReadOnly(V1Fields.InternalPaths.Keys.ToArray()),
            V1Limits.MaximumSelectionIds, V1Limits.MaximumSubmissionChanges);
    }
}
