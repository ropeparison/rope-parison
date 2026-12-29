using RopeParison.Display;
using RopeParison.Protocol;
namespace RopeParison.Sharing;

public sealed class ComparisonView
{
    // The link writer only reads settings, so the display configuration can be shared.
    internal ComparisonView WithSelection(RopeFilterADto filter)
    {
        var copy = (ComparisonView)MemberwiseClone();
        copy.Filter = filter;
        return copy;
    }

    public static RopeFilterADto DefaultFilter() => new()
    {
        Categorys = [Category.Single], DiameterMin = 6.5, DiameterMax = 11.5,
        MassPerUnitLengthMin = 30, MassPerUnitLengthMax = 90
    };

    public RopeFilterADto Filter { get; set; } = DefaultFilter();
    public string? X { get; set; }
    public string? Y { get; set; }
    public string? Size { get; set; }
    public string[]? Lines { get; set; }
    public bool Labels { get; set; } = true;
    public ColumnVisibilitySettings Columns { get; set; } = new();
    public string[]? VisibleFields { get; set; }
    public ViewSort[] Sorts { get; set; } = [];
    public ViewFilter[] TableFilters { get; set; } = [];
    public bool Advanced { get; set; }
}
public sealed record ViewSort(string Field, bool Descending);

public sealed record ViewFilter(string Field, string Operator, string? Value, string Predicate, bool MatchCase);
