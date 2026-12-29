using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using RopeParison.Protocol;
namespace RopeParison.Sharing;

public static class ComparisonUrl
{
    public const int MaxLength = 6000;
    internal static readonly JsonSerializerOptions Json = new() { MaxDepth = 8 };

    public static ComparisonView Read(string uri, out string? warning)
    {
        warning = null;
        try
        {
            var query = new Uri(uri).Query;
            if (query.Length > MaxLength) throw new FormatException();
            var values = QueryHelpers.ParseQuery(query);
            if (values.Count == 0) return new();
            if (values.Any(x => x.Value.Count != 1) || !values.TryGetValue("v", out var version) || version != "1")
                throw new FormatException();

            var view = values.ContainsKey("filter") ? ReadLegacy(values) :
                ComparisonParameters.Parse(values.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.OrdinalIgnoreCase));
            ComparisonValidation.Validate(view);
            return view;
        }
        catch (Exception e) when (e is JsonException or FormatException or ArgumentException or OverflowException)
        {
            warning = "This comparison link contains invalid or unsupported settings. The default view is shown.";
            return new();
        }
    }

    public static string Write(string uri, ComparisonView view)
    {
        ComparisonValidation.Validate(view);
        var query = "?" + string.Join("&", ComparisonParameters.Format(view).Select(pair =>
            pair.Key + "=" + Uri.EscapeDataString(pair.Value).Replace("%2C", ",")));
        if (query.Length > MaxLength) throw new FormatException();
        return new Uri(uri).GetLeftPart(UriPartial.Path) + query;
    }

    public static RopePropertyInformationDto Attribute(string? key, RopePropertyInformationDto fallback, bool numeric = false) =>
        new RopePropertyInformationsDto().All.FirstOrDefault(x => x.LogicalName == key &&
            (!numeric || ComparisonValidation.Numeric.Contains(key!))) ?? fallback;

    // Every link produced by the original local implementation included filter.
    private static ComparisonView ReadLegacy(Dictionary<string, StringValues> values)
    {
        if (values.Keys.Any(k => k is not ("v" or "filter" or "x" or "y" or "size" or "lines" or
            "labels" or "columns" or "visible" or "sort" or "where" or "advanced"))) throw new FormatException();
        var view = new ComparisonView();
        if (values.TryGetValue("filter", out var filter)) view.Filter = JsonSerializer.Deserialize<RopeFilterADto>(filter.ToString(), Json) ?? throw new FormatException();
        if (values.TryGetValue("x", out var x)) view.X = x.ToString();
        if (values.TryGetValue("y", out var y)) view.Y = y.ToString();
        if (values.TryGetValue("size", out var size)) view.Size = size.ToString();
        if (values.TryGetValue("lines", out var lines)) view.Lines = JsonSerializer.Deserialize<string[]>(lines.ToString(), Json) ?? throw new FormatException();
        if (values.TryGetValue("labels", out var labels)) view.Labels = labels == "1" ? true : labels == "0" ? false : throw new FormatException();
        if (values.TryGetValue("columns", out var columns)) view.Columns = JsonSerializer.Deserialize<Display.ColumnVisibilitySettings>(columns.ToString(), Json) ?? throw new FormatException();
        if (values.TryGetValue("visible", out var visible)) view.VisibleFields = JsonSerializer.Deserialize<string[]>(visible.ToString(), Json) ?? throw new FormatException();
        if (values.TryGetValue("sort", out var sort)) view.Sorts = JsonSerializer.Deserialize<ViewSort[]>(sort.ToString(), Json) ?? throw new FormatException();
        if (values.TryGetValue("where", out var where)) view.TableFilters = JsonSerializer.Deserialize<ViewFilter[]>(where.ToString(), Json) ?? throw new FormatException();
        if (values.TryGetValue("advanced", out var advanced)) view.Advanced = advanced == "1" ? true : advanced == "0" ? false : throw new FormatException();
        return view;
    }
}
