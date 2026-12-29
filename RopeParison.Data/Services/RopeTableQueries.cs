using System.Globalization;
using System.Linq.Expressions;
using RopeParison.Data.Model;
using RopeParison.Protocol;

namespace RopeParison.Data.Services;

internal static class RopeTableQueries
{
    private static readonly ParameterExpression Row = Expression.Parameter(typeof(Rope), "rope");
    private static readonly Dictionary<string, Expression> Fields = CreateFields();

    private static Dictionary<string, Expression> CreateFields()
    {
        var fields = new Dictionary<string, Expression>(StringComparer.Ordinal);
        var measurements = new[] { nameof(Rope.Area), nameof(Rope.Density), nameof(Rope.CoreArea),
            nameof(Rope.CoreDiameter), nameof(Rope.SheathArea), nameof(Rope.SheathThickness) };
        foreach (var property in typeof(Rope).GetProperties())
        {
            // Preserve nested grid keys without exposing a second, flat set of field names.
            if (measurements.Contains(property.Name))
            {
                fields[$"RopeCalculatedParameterSet.{property.Name}"] = Expression.Property(Row, property);
                continue;
            }
            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            if (type == typeof(string) || type == typeof(double) || type == typeof(int) || type == typeof(bool))
                fields[property.Name] = Expression.Property(Row, property);
        }
        fields["Brand.Name"] = Expression.Property(Expression.Property(Row, nameof(Rope.Brand)), nameof(Brand.Name));

        // Build a SQL-translatable CASE from the same authoritative labels used
        // by the DTO mapper. Never call the attribute/DTO helper inside SQL.
        Expression label = Expression.Constant("");
        foreach (var category in Enum.GetValues<Category>().Reverse())
            label = Expression.Condition(Expression.Equal(Expression.Property(Row, nameof(Rope.Category)), Expression.Constant(category)),
                Expression.Constant(category.ToDto().DisplayName), label);
        fields["Category.DisplayName"] = label;
        return fields;
    }

    private static Expression Field(string? name) => name != null && Fields.TryGetValue(name, out var field)
        ? field : throw new ArgumentException("Unsupported table field.");

    public static IQueryable<Rope> Filter(IQueryable<Rope> query, List<RopeColumnFilter> filters)
    {
        var budget = 64;
        foreach (var filter in filters)
            query = query.Where(Expression.Lambda<Func<Rope, bool>>(Predicate(filter, 0, ref budget), Row));
        return query;
    }

    private static Expression Predicate(RopeColumnFilter filter, int depth, ref int budget)
    {
        if (filter == null || depth > 8 || --budget < 0) throw new ArgumentException("Table filter is too complex.");
        if (filter.Children != null)
        {
            if (filter.Children.Count == 0 || filter.Condition is not ("and" or "or")) throw new ArgumentException("Invalid filter group.");
            Expression? combined = null;
            foreach (var child in filter.Children)
            {
                var next = Predicate(child, depth + 1, ref budget);
                combined = combined == null ? next : filter.Condition == "or" ? Expression.OrElse(combined, next) : Expression.AndAlso(combined, next);
            }
            return combined!;
        }
        var member = Field(filter.Field);
        var op = filter.Operator.ToLowerInvariant();
        var canBeNull = !member.Type.IsValueType || Nullable.GetUnderlyingType(member.Type) != null;
        if (op is "isnull" or "isnotnull" || filter.Value == null && op is "equal" or "notequal")
        {
            var equals = op is "equal" or "isnull";
            return canBeNull ? equals ? Expression.Equal(member, Expression.Constant(null, member.Type)) : Expression.NotEqual(member, Expression.Constant(null, member.Type)) : Expression.Constant(!equals);
        }
        if (member.Type == typeof(string))
        {
            var value = filter.Value ?? "";
            var present = Expression.NotEqual(member, Expression.Constant(null, typeof(string)));
            if (op is "isempty" or "isnotempty")
                return op == "isempty" ? Expression.Equal(member, Expression.Constant("")) : Expression.AndAlso(present, Expression.NotEqual(member, Expression.Constant("")));
            if (filter.IgnoreCase) { member = Expression.Call(member, nameof(string.ToLower), Type.EmptyTypes); value = value.ToLowerInvariant(); }
            var constant = Expression.Constant(value);
            if (op is "equal" or "notequal") return op == "equal" ? Expression.Equal(member, constant) : Expression.NotEqual(member, constant);
            var method = op switch
            {
                "contains" or "doesnotcontain" => nameof(string.Contains),
                "startswith" or "doesnotstartwith" => nameof(string.StartsWith),
                "endswith" or "doesnotendwith" => nameof(string.EndsWith),
                _ => throw new ArgumentException("Unsupported text filter operator.")
            };
            Expression match = Expression.Call(member, method, Type.EmptyTypes, constant);
            if (op.StartsWith("doesnot", StringComparison.Ordinal)) match = Expression.Not(match);
            return Expression.AndAlso(present, match);
        }
        var type = Nullable.GetUnderlyingType(member.Type) ?? member.Type;
        object parsed;
        try { parsed = Convert.ChangeType(filter.Value, type, CultureInfo.InvariantCulture)!; }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException) { throw new ArgumentException("Invalid table filter value."); }
        if (parsed is double number && !double.IsFinite(number)) throw new ArgumentException("Invalid table filter value.");
        Expression right = Expression.Constant(parsed, type);
        if (member.Type != type) right = Expression.Convert(right, member.Type);
        return op switch
        {
            "equal" => Expression.Equal(member, right), "notequal" => Expression.NotEqual(member, right),
            "greaterthan" => Expression.GreaterThan(member, right), "greaterthanorequal" => Expression.GreaterThanOrEqual(member, right),
            "lessthan" => Expression.LessThan(member, right), "lessthanorequal" => Expression.LessThanOrEqual(member, right),
            _ => throw new ArgumentException("Unsupported numeric filter operator.")
        };
    }

    public static IQueryable<Rope> Sort(IQueryable<Rope> query, List<RopeSort> sorts)
    {
        if (sorts.Count == 0) return query.OrderBy(r => r.Name).ThenBy(r => r.RopeId);
        for (var index = 0; index < sorts.Count; index++)
        {
            var member = Field(sorts[index].Field);
            var method = (index == 0 ? "OrderBy" : "ThenBy") + (sorts[index].Descending ? "Descending" : "");
            query = query.Provider.CreateQuery<Rope>(Expression.Call(typeof(Queryable), method, new[] { typeof(Rope), member.Type }, query.Expression,
                Expression.Quote(Expression.Lambda(member, Row))));
        }
        return ((IOrderedQueryable<Rope>)query).ThenBy(r => r.RopeId);
    }

    public static IQueryable<object?> Values(IQueryable<Rope> query, string field) =>
        query.Select(Expression.Lambda<Func<Rope, object?>>(Expression.Convert(Field(field), typeof(object)), Row));
}
