using RopeParison.Protocol;
namespace RopeParison.Sharing;

internal static class ComparisonValidation
{
    public static readonly HashSet<string> Fields = new(new RopePropertyInformationsDto().All.Select(x => x.LogicalName!).Where(x => x != null), StringComparer.Ordinal);
    public static readonly HashSet<string> Numeric = new(new RopePropertyInformationsDto().All.Where(x => x.Type is RopePropertyInformationType.Int or RopePropertyInformationType.Double).Select(x => x.LogicalName!), StringComparer.Ordinal);
    public static readonly HashSet<string> GridFields = new(Fields.Select(x => x == "Category.Name" ? "Category.DisplayName" : x), StringComparer.Ordinal);
    public static void Validate(ComparisonView view)
    {
        var f = view.Filter ?? throw new FormatException();
        if (f.RopeIds is { Count: > 500 } || f.RopeIds?.Any(x => x <= 0) == true || f.BrandIds == null || f.BrandIds.Count > 500 || f.BrandIds.Any(x => x <= 0)
            || f.Categorys?.Any(x => !Enum.IsDefined(x)) == true || f.Categorys is { Count: > 5 }) throw new FormatException();
        Range(f.DiameterMin, f.DiameterMax, 6, 12); Range(f.MassPerUnitLengthMin, f.MassPerUnitLengthMax, 20, 100); Range(f.SheathPercentageMin, f.SheathPercentageMax, 20, 70);
        if (view.X != null && !Fields.Contains(view.X) || view.Y != null && !Numeric.Contains(view.Y) || view.Size != null && !Numeric.Contains(view.Size)) throw new FormatException();
        if (view.Lines != null && (view.Lines.Length != 4 || view.Lines.Any(x => x != "" && !Numeric.Contains(x)))) throw new FormatException();
        if (view.VisibleFields != null && (view.VisibleFields.Length > GridFields.Count || view.VisibleFields.Any(x => !GridFields.Contains(x)))) throw new FormatException();
        SharedTableFilters.Validate(view.TableFilters);
        if (view.Columns == null || view.Sorts == null || view.Sorts.Length > 24 || view.Sorts.Any(x => x == null || !GridFields.Contains(x.Field))) throw new FormatException();
    }
    private static void Range(double? min, double? max, double lower, double upper)
    {
        if (min.HasValue != max.HasValue || min.HasValue && (!double.IsFinite(min.Value) || !double.IsFinite(max!.Value) || min < lower || max > upper || min > max)) throw new FormatException();
    }
}
