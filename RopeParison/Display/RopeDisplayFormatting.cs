using RopeParison.Protocol;

namespace RopeParison.Display;

public static class RopeDisplayFormatting
{
    public static string Label(this RopePropertyInformationDto attribute) =>
        attribute.Name + (attribute.Unit.Length == 0 ? "" : $" ({attribute.Unit})");

    // Preserve the existing grid and tooltip precision; raw values stay numeric.
    public static string? GridFormat(RopePropertyInformationDto attribute) => attribute.LogicalName switch
    {
        "Diameter" or "SheathPercentage" or "SheathSlippage" => null,
        _ => attribute.Type == RopePropertyInformationType.String ? null : "##0.##"
    };

    public static string TooltipFormat(RopePropertyInformationDto attribute) =>
        attribute.Type == RopePropertyInformationType.Int ? "#0" : "#0.0";
}
