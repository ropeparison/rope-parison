using RopeParison.Protocol;
namespace RopeParison.Sharing;

public static class SharedTableFilters
{

    private static readonly HashSet<string> Integers = new RopePropertyInformationsDto().All
        .Where(x => x.Type == RopePropertyInformationType.Int).Select(x => x.LogicalName!).ToHashSet();

    public static void Validate(ViewFilter[] filters)
    {
        if (filters == null || filters.Length > 32) throw new FormatException();
        foreach (var item in filters)
        {
            if (item == null || !ComparisonValidation.GridFields.Contains(item.Field) ||
                item.Value?.Length > 150 || item.Predicate is not ("and" or "or"))
                throw new FormatException();

            var equality = item.Operator is "Equal" or "NotEqual";
            if (item.Value == null)
            {
                if (!equality) throw new FormatException();
                continue;
            }
            if (!ComparisonValidation.Numeric.Contains(item.Field))
            {
                if (!equality && item.Operator is not ("Contains" or "StartsWith" or "EndsWith"))
                    throw new FormatException();
                continue;
            }
            if (!equality && item.Operator is not ("GreaterThan" or "GreaterThanOrEqual" or "LessThan" or "LessThanOrEqual"))
                throw new FormatException();
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            if (Integers.Contains(item.Field))
            {
                if (!int.TryParse(item.Value, System.Globalization.NumberStyles.Integer, culture, out _))
                    throw new FormatException();
            }
            else if (!double.TryParse(item.Value, System.Globalization.NumberStyles.Float, culture, out var number)
                     || !double.IsFinite(number)) throw new FormatException();
        }
        foreach (var group in filters.GroupBy(x => x.Field)) Condition(group);
    }

    // The first predicate has no predecessor. A flat column cannot express nested groups.
    private static string Condition(IEnumerable<ViewFilter> filters)
    {
        var conditions = filters.Skip(1).Select(x => x.Predicate).Distinct().ToArray();
        if (conditions.Length > 1) throw new FormatException();
        return conditions.FirstOrDefault() ?? "and";
    }

    public static List<RopeColumnFilter> ToQuery(IEnumerable<ViewFilter> filters) =>
        filters.GroupBy(x => x.Field).Select(group => new RopeColumnFilter
        {
            Condition = Condition(group),
            Children = group.Select(x => new RopeColumnFilter
            {
                Field = x.Field, Operator = x.Operator.ToLowerInvariant(),
                Value = x.Value, IgnoreCase = !x.MatchCase
            }).ToList()
        }).ToList();
}
