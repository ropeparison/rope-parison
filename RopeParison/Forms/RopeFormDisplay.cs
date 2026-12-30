using System.Globalization;
using System.Text.Json;
using RopeParison.Display;
using RopeParison.Protocol;

namespace RopeParison.Forms;

public static class RopeFormDisplay
{
    private static readonly RopePropertyInformationsDto Metadata = new();
    private static readonly HashSet<RopeProperty> CategoryMeasurements = new(CategoryRules.GetApplicableMeasurements(Category.Triple));

    public static RopeDto CreateProposal(RopeDto current) =>
        JsonSerializer.Deserialize<RopeDto>(JsonSerializer.Serialize(current))!;

    public static IEnumerable<RopePropertyInformationDto> Fields(RopeDto rope) => Metadata.All.Where(m =>
        !m.LogicalName.StartsWith("RopeCalculatedParameterSet.") &&
        (!Enum.TryParse<RopeProperty>(m.LogicalName, out var field) || !CategoryMeasurements.Contains(field) || CategoryRules.Supports(rope.Category?.Category, field)));

    public static string Label(RopeEditSuggestionDto change) => Label(change.RopeProperty);

    public static string Label(RopeProperty field) =>
        Metadata.All.FirstOrDefault(m => m.LogicalName == field.ToString() ||
            (field == RopeProperty.Brand && m.LogicalName == "Brand.Name") ||
            (field == RopeProperty.Category && m.LogicalName == "Category.Name"))?.Label() ?? field.ToString();

    public static string Value(RopeDto rope, string path)
    {
        if (path == "Category.Name") return rope.Category?.DisplayName ?? "Not specified";
        object? value = rope;
        foreach (var part in path.Split('.')) value = value?.GetType().GetProperty(part)?.GetValue(value);
        return Text(value);
    }

    public static string ProposedValue(RopeEditSuggestionDto change) => change.RopeProperty switch
    {
        RopeProperty.Brand => change.Brand?.Name ?? "Not specified",
        RopeProperty.Category => change.Category?.DisplayName ?? "Not specified",
        _ => Text(change.GetType().GetProperty(change.RopeProperty.ToString())?.GetValue(change))
    };

    public static string CurrentValue(RopeDto rope, RopeEditSuggestionDto change) => Value(rope, change.RopeProperty switch
    {
        RopeProperty.Brand => "Brand.Name",
        RopeProperty.Category => "Category.Name",
        _ => change.RopeProperty.ToString()
    });

    private static string Text(object? value) => Convert.ToString(value, CultureInfo.CurrentCulture) is { Length: > 0 } text ? text : "Not specified";
}
