namespace RopeParison.Sharing;

// Public names remain stable across UI labels and model renames.
internal static class ComparisonFields
{
    private static readonly Dictionary<string, string> Fields = new()
    {
        ["name"] = "Name", ["brand"] = "Brand.Name", ["category"] = "Category.Name",
        ["weight"] = "MassPerUnitLength", ["diameter"] = "Diameter", ["sheath"] = "SheathPercentage",
        ["slippage"] = "SheathSlippage", ["area"] = "RopeCalculatedParameterSet.Area",
        ["core-area"] = "RopeCalculatedParameterSet.CoreArea",
        ["core-diameter"] = "RopeCalculatedParameterSet.CoreDiameter",
        ["sheath-area"] = "RopeCalculatedParameterSet.SheathArea",
        ["sheath-thickness"] = "RopeCalculatedParameterSet.SheathThickness",
        ["density"] = "RopeCalculatedParameterSet.Density",
        ["impact-55"] = "ImpactForce55kgOneStrand", ["impact-80"] = "ImpactForce80kgOneStrand",
        ["impact-80-pair"] = "ImpactForce80kgTwoStrand",
        ["static-80"] = "StaticElongation80kgOneStrand", ["static-80-pair"] = "StaticElongation80kgTwoStrand",
        ["dynamic-55"] = "DynamicElongation55kgOneStrand", ["dynamic-80"] = "DynamicElongation80kgOneStrand",
        ["dynamic-80-pair"] = "DynamicElongation80kgTwoStrand",
        ["drops-55"] = "DropsBeforeBreak55kgOneStrand", ["drops-80"] = "DropsBeforeBreak80kgOneStrand",
        ["drops-80-pair"] = "DropsBeforeBreak80kgTwoStrand"
    };
    private static readonly Dictionary<string, string> Names = Fields.ToDictionary(x => x.Value, x => x.Key);

    public static string Name(string field) => field == "Category.DisplayName" ? "category" :
        Names.GetValueOrDefault(field) ?? throw new FormatException();
    public static string Chart(string name) => Fields.GetValueOrDefault(name) ?? throw new FormatException();
    public static string Grid(string name) => name == "category" ? "Category.DisplayName" : Chart(name);
}
