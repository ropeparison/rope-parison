using System.Globalization;
using System.Text.Json;
using RopeParison.Display;
using RopeParison.Protocol;
using static RopeParison.Sharing.ComparisonFields;

namespace RopeParison.Sharing;

internal static class ComparisonParameters
{
    private static readonly Dictionary<string, Category> Categories = new()
    {
        ["single"] = Category.Single, ["half"] = Category.Half, ["twin"] = Category.Twin,
        ["half-twin"] = Category.HalfTwin, ["triple"] = Category.Triple
    };

    public static Dictionary<string, string> Format(ComparisonView view)
    {
        var result = new Dictionary<string, string> { ["v"] = "1" };
        var f = view.Filter;
        if (f.RopeIds != null)
            result["ropes"] = List(f.RopeIds);
        else
        {
            var defaults = ComparisonView.DefaultFilter();
            if (f.Categorys == null) result["category"] = "all";
            else if (!f.Categorys.SequenceEqual(defaults.Categorys!))
                result["category"] = List(f.Categorys.Select(c => Categories.Single(x => x.Value == c).Key));
            if (f.BrandIds.Count > 0) result["brand"] = List(f.BrandIds);
            AddRange("diameter", f.DiameterMin, f.DiameterMax, defaults.DiameterMin, defaults.DiameterMax);
            AddRange("weight", f.MassPerUnitLengthMin, f.MassPerUnitLengthMax, defaults.MassPerUnitLengthMin, defaults.MassPerUnitLengthMax);
            AddRange("sheath", f.SheathPercentageMin, f.SheathPercentageMax);
        }
        if (f.IncludeUnverified) result["unverified"] = "1";
        if (view.X != null) result["x"] = Name(view.X);
        if (view.Y != null) result["y"] = Name(view.Y);
        if (view.Size != null) result["size"] = Name(view.Size);
        if (view.Lines != null) result["lines"] = List(view.Lines.Select(x => x == "" ? "" : Name(x)));
        if (!view.Labels) result["labels"] = "0";
        if (view.Advanced) result["advanced"] = "1";
        if (view.VisibleFields != null) result["columns"] = List(view.VisibleFields.Select(Name));
        if (view.Sorts.Length > 0) result["sort"] = List(view.Sorts.Select(x => Name(x.Field) + (x.Descending ? "-desc" : "")));
        if (view.TableFilters.Length > 0)
            result["where"] = JsonSerializer.Serialize(view.TableFilters.Select(x => x with { Field = Name(x.Field) }), ComparisonUrl.Json);
        var changes = new List<string>();
        var original = new ColumnVisibilitySettings();
        foreach (var group in Groups)
            if (group.Value.Get(view.Columns) != group.Value.Get(original)) changes.Add(group.Key);
        if (changes.Count > 0) result["toggle"] = List(changes);
        return result;

        void AddRange(string name, double? min, double? max, double? low = null, double? high = null)
        {
            if (min != low || max != high)
                result[name] = min == null ? "all" : FormattableString.Invariant($"{min}-{max}");
        }
    }

    public static ComparisonView Parse(Dictionary<string, string> values)
    {
        var view = new ComparisonView();
        values.Remove("v");
        if (values.Remove("ropes", out var ids))
            view.Filter = new() { RopeIds = Ids(ids) };
        else
        {
            var f = view.Filter;
            if (values.Remove("category", out var categories))
                f.Categorys = categories == "all" ? null : Items(categories).Select(x =>
                    Categories.TryGetValue(x, out var c) ? c : throw new FormatException()).ToList();
            if (values.Remove("brand", out var brands)) f.BrandIds = Ids(brands);
            if (values.Remove("diameter", out var diameter)) (f.DiameterMin, f.DiameterMax) = Range(diameter);
            if (values.Remove("weight", out var weight)) (f.MassPerUnitLengthMin, f.MassPerUnitLengthMax) = Range(weight);
            if (values.Remove("sheath", out var sheath)) (f.SheathPercentageMin, f.SheathPercentageMax) = Range(sheath);
        }
        if (values.Remove("unverified", out var unverified)) view.Filter.IncludeUnverified = Flag(unverified);
        if (values.Remove("x", out var x)) view.X = Chart(x);
        if (values.Remove("y", out var y)) view.Y = Chart(y);
        if (values.Remove("size", out var size)) view.Size = Chart(size);
        if (values.Remove("lines", out var lines))
            view.Lines = lines.Split(',').Select(field => field == "" ? "" : Chart(field)).ToArray();
        if (values.Remove("labels", out var labels)) view.Labels = Flag(labels);
        if (values.Remove("advanced", out var advanced)) view.Advanced = Flag(advanced);
        if (values.Remove("columns", out var columns)) view.VisibleFields = Items(columns).Select(Grid).ToArray();
        if (values.Remove("sort", out var sort)) view.Sorts = sort.Split(',').Select(ParseSort).ToArray();
        if (values.Remove("where", out var where))
        {
            var filters = JsonSerializer.Deserialize<ViewFilter[]>(where, ComparisonUrl.Json) ?? throw new FormatException();
            view.TableFilters = filters.Select(item => item?.Field == null ? throw new FormatException() :
                item with { Field = Grid(item.Field) }).ToArray();
        }
        if (values.Remove("toggle", out var groups))
            foreach (var key in groups.Split(',').Distinct())
            {
                if (!Groups.TryGetValue(key, out var group)) throw new FormatException();
                group.Set(view.Columns, !group.Get(view.Columns));
            }
        if (values.Count != 0) throw new FormatException();
        return view;
    }

    private static string List<T>(IEnumerable<T> items) => string.Join(",", items) is { Length: > 0 } s ? s : "none";
    private static string[] Items(string value) => value == "none" ? [] : value.Split(',');
    private static List<int> Ids(string value) => Items(value).Select(x =>
        int.Parse(x, NumberStyles.None, CultureInfo.InvariantCulture)).ToList();
    private static bool Flag(string value) => value switch { "1" => true, "0" => false, _ => throw new FormatException() };

    private static ViewSort ParseSort(string value)
    {
        var desc = value.EndsWith("-desc", StringComparison.Ordinal);
        return new(Grid(desc ? value[..^5] : value), desc);
    }

    private static (double?, double?) Range(string value)
    {
        if (value == "all") return (null, null);
        if (value.Split('-') is not [var low, var high]) throw new FormatException();
        return (Number(low), Number(high));
        static double Number(string n) => double.Parse(n, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
    }

    private static readonly Dictionary<string, (Func<ColumnVisibilitySettings, bool> Get, Action<ColumnVisibilitySettings, bool> Set)> Groups = new()
    {
        ["id"] = (c => c.ShowId, (c,v) => c.ShowId = v),
        ["category"] = (c => c.ShowCategory, (c,v) => c.ShowCategory = v),
        ["basic"] = (c => c.ShowBasic, (c,v) => c.ShowBasic = v),
        ["impact"] = (c => c.ShowImpactForce, (c,v) => c.ShowImpactForce = v),
        ["static"] = (c => c.ShowStaticElongation, (c,v) => c.ShowStaticElongation = v),
        ["dynamic"] = (c => c.ShowDynamicElongation, (c,v) => c.ShowDynamicElongation = v),
        ["drops"] = (c => c.ShowDropsBeforeBreak, (c,v) => c.ShowDropsBeforeBreak = v),
        ["extra"] = (c => c.ShowExtraPhysicalProperties, (c,v) => c.ShowExtraPhysicalProperties = v),
        ["single"] = (c => c.SelectedSingle, (c,v) => c.SelectedSingle = v),
        ["half"] = (c => c.SelectedHalf, (c,v) => c.SelectedHalf = v),
        ["twin"] = (c => c.SelectedTwin, (c,v) => c.SelectedTwin = v),
    };
}
