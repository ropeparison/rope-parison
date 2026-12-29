using RopeParison.Protocol;
using RopeParison.Protocol.Http.V1;

namespace RopeParison.Logic.Http.V1;

public static class V1ReadMapper
{
    public static RopeFilterADto Selection(RopeSelection selection)
    {
        if (selection == null) throw new ApiContractException("selection", "Provide a selection object.");
        Ids(selection.RopeIds, "selection.ropeIds");
        Ids(selection.BrandIds, "selection.brandIds");
        if (selection.Categories?.Any(c => !Enum.IsDefined(c)) == true) throw new ApiContractException("selection.categories", "Select supported category codes.");
        if (selection.Categories?.Count > 5) throw new ApiContractException("selection.categories", "Select at most five category codes.");
        Range(selection.DiameterMinMm, selection.DiameterMaxMm, "selection.diameterMinMm", "selection.diameterMaxMm");
        Range(selection.MassMinGramsPerMetre, selection.MassMaxGramsPerMetre, "selection.massMinGramsPerMetre", "selection.massMaxGramsPerMetre");
        Range(selection.SheathPercentageMin, selection.SheathPercentageMax, "selection.sheathPercentageMin", "selection.sheathPercentageMax");
        return new()
        {
            RopeIds = selection.RopeIds?.ToList(), BrandIds = selection.BrandIds?.ToList() ?? new(),
            Categorys = selection.Categories?.Select(V1Fields.ToInternal).ToList(),
            DiameterMin = selection.DiameterMinMm, DiameterMax = selection.DiameterMaxMm,
            MassPerUnitLengthMin = selection.MassMinGramsPerMetre, MassPerUnitLengthMax = selection.MassMaxGramsPerMetre,
            SheathPercentageMin = selection.SheathPercentageMin, SheathPercentageMax = selection.SheathPercentageMax,
            IncludeUnverified = selection.IncludeUnverified
        };
    }

    public static RopeTableQuery Page(RopePageRequest request)
    {
        if (request.Skip < 0) throw new ApiContractException("skip", "Use a nonnegative offset.");
        if (request.Take < 1 || request.Take > RopeReadLimits.MaximumPageSize)
            throw new ApiContractException("take", $"Use 1–{RopeReadLimits.MaximumPageSize} rows per page.");
        if (request.Sorts == null || request.Sorts.Count > 8) throw new ApiContractException("sorts", "Use at most eight sort fields.");
        return new() { Skip = request.Skip, Take = request.Take, Sorts = request.Sorts.Select(s =>
        {
            if (s == null || s.Field == null || !V1Fields.InternalPaths.TryGetValue(s.Field, out var path))
                throw new ApiContractException("sorts", "Use a supported v1 sort field.");
            return new RopeSort(path == "Category.Name" ? "Category.DisplayName" : path, s.Descending);
        }).ToList() };
    }

    private static void Ids(IReadOnlyList<int>? ids, string field)
    {
        if (ids?.Count > V1Limits.MaximumSelectionIds || ids?.Any(id => id <= 0) == true)
            throw new ApiContractException(field, $"Use at most {V1Limits.MaximumSelectionIds} positive IDs.");
    }
    private static void Range(double? min, double? max, string minField, string maxField)
    {
        if (min.HasValue && !double.IsFinite(min.Value)) throw new ApiContractException(minField, "Use a finite minimum.");
        if (max.HasValue && !double.IsFinite(max.Value)) throw new ApiContractException(maxField, "Use a finite maximum.");
        if (min > max) throw new ApiContractException(minField, "Minimum must not exceed maximum.");
    }
}
