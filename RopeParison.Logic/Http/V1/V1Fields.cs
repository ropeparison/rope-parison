using RopeParison.Protocol;
using RopeParison.Protocol.Http.V1;

namespace RopeParison.Logic.Http.V1;

public static class V1Fields
{
    public static IReadOnlyDictionary<string, string> InternalPaths { get; } = new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(new Dictionary<string, string>
    {
        ["name"] = "Name", ["brand"] = "Brand.Name", ["category"] = "Category.Name",
        ["diameterMm"] = "Diameter",
        ["massPerMetreGrams"] = "MassPerUnitLength",
        ["sheathPercentage"] = "SheathPercentage",
        ["sheathSlippage"] = "SheathSlippage",
        ["impactForce55kgOneStrandKn"] = "ImpactForce55kgOneStrand",
        ["impactForce80kgOneStrandKn"] = "ImpactForce80kgOneStrand",
        ["impactForce80kgTwoStrandKn"] = "ImpactForce80kgTwoStrand",
        ["staticElongation80kgOneStrandPercentage"] = "StaticElongation80kgOneStrand",
        ["staticElongation80kgTwoStrandPercentage"] = "StaticElongation80kgTwoStrand",
        ["dynamicElongation55kgOneStrandPercentage"] = "DynamicElongation55kgOneStrand",
        ["dynamicElongation80kgOneStrandPercentage"] = "DynamicElongation80kgOneStrand",
        ["dynamicElongation80kgTwoStrandPercentage"] = "DynamicElongation80kgTwoStrand",
        ["dropsBeforeBreak55kgOneStrand"] = "DropsBeforeBreak55kgOneStrand",
        ["dropsBeforeBreak80kgOneStrand"] = "DropsBeforeBreak80kgOneStrand",
        ["dropsBeforeBreak80kgTwoStrand"] = "DropsBeforeBreak80kgTwoStrand",
        ["areaMm2"] = "RopeCalculatedParameterSet.Area",
        ["sheathAreaMm2"] = "RopeCalculatedParameterSet.SheathArea",
        ["coreAreaMm2"] = "RopeCalculatedParameterSet.CoreArea",
        ["coreDiameterMm"] = "RopeCalculatedParameterSet.CoreDiameter",
        ["radialSheathThicknessMm"] = "RopeCalculatedParameterSet.SheathThickness",
        ["densityGramsPerMm3"] = "RopeCalculatedParameterSet.Density"
    });

    public static string ForProperty(RopeProperty property) => property == RopeProperty.Brand ? "brandId" :
        InternalPaths.Single(p => p.Value == (property == RopeProperty.Category ? "Category.Name" : property.ToString())).Key;

    public static Category ToInternal(ApiCategory category) => category switch
    {
        ApiCategory.Single => Category.Single, ApiCategory.Half => Category.Half, ApiCategory.Twin => Category.Twin,
        ApiCategory.HalfTwin => Category.HalfTwin, ApiCategory.Triple => Category.Triple,
        _ => throw new ApiContractException("values.category", "Select a supported category.")
    };

    public static ApiCategory FromInternal(Category category) => category switch
    {
        Category.Single => ApiCategory.Single, Category.Half => ApiCategory.Half, Category.Twin => ApiCategory.Twin,
        Category.HalfTwin => ApiCategory.HalfTwin, Category.Triple => ApiCategory.Triple,
        _ => throw new ArgumentOutOfRangeException(nameof(category))
    };
}
