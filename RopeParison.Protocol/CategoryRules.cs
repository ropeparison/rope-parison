namespace RopeParison.Protocol;

// Pure applicability policy shared by validation, normalization and clients.
// Existing Single/Half/Twin measurement requirements are preserved.
public static class CategoryRules
{
    [Flags] private enum Rating { None = 0, Single = 1, Half = 2, Twin = 4 }

    private static readonly IReadOnlyList<RopeProperty> Measurements = Array.AsReadOnly(new[]
    {
        RopeProperty.ImpactForce55kgOneStrand,
        RopeProperty.ImpactForce80kgOneStrand,
        RopeProperty.ImpactForce80kgTwoStrand,
        RopeProperty.StaticElongation80kgOneStrand,
        RopeProperty.StaticElongation80kgTwoStrand,
        RopeProperty.DynamicElongation55kgOneStrand,
        RopeProperty.DynamicElongation80kgOneStrand,
        RopeProperty.DynamicElongation80kgTwoStrand,
        RopeProperty.DropsBeforeBreak55kgOneStrand,
        RopeProperty.DropsBeforeBreak80kgOneStrand,
        RopeProperty.DropsBeforeBreak80kgTwoStrand,
    });

    private static readonly Dictionary<Category, IReadOnlyList<RopeProperty>> Applicable =
        Enum.GetValues<Category>().ToDictionary(c => c,
            c => (IReadOnlyList<RopeProperty>)Array.AsReadOnly(Measurements.Where(m => Supports(c, m)).ToArray()));

    public static IReadOnlyList<RopeProperty> GetApplicableMeasurements(Category? category) =>
        category.HasValue && Applicable.TryGetValue(category.Value, out var fields) ? fields : Array.Empty<RopeProperty>();

    public static bool Supports(Category? category, RopeProperty measurement)
    {
        var ratings = category switch
        {
            Category.Single => Rating.Single,
            Category.Half => Rating.Half,
            Category.Twin => Rating.Twin,
            Category.HalfTwin => Rating.Half | Rating.Twin,
            Category.Triple => Rating.Single | Rating.Half | Rating.Twin,
            _ => Rating.None
        };
        var requiredRating = measurement switch
        {
            RopeProperty.ImpactForce55kgOneStrand or RopeProperty.DynamicElongation55kgOneStrand or RopeProperty.DropsBeforeBreak55kgOneStrand => Rating.Half,
            RopeProperty.ImpactForce80kgOneStrand or RopeProperty.DynamicElongation80kgOneStrand or RopeProperty.DropsBeforeBreak80kgOneStrand => Rating.Single,
            RopeProperty.ImpactForce80kgTwoStrand or RopeProperty.StaticElongation80kgTwoStrand or RopeProperty.DynamicElongation80kgTwoStrand or RopeProperty.DropsBeforeBreak80kgTwoStrand => Rating.Twin,
            RopeProperty.StaticElongation80kgOneStrand => Rating.Single | Rating.Half,
            _ => throw new ArgumentOutOfRangeException(nameof(measurement), "Not a category-dependent measurement.")
        };
        return (ratings & requiredRating) != 0;
    }
}
