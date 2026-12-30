using RopeParison.Protocol;
using Syncfusion.Blazor.Charts;

namespace RopeParison.GraphHelpers;

/// <summary>How a chart draws each category. The colours are in wwwroot/css/category-colours.css.</summary>
public static class CategoryMark
{
    /// <summary>The gradient drawn by RP_CategoryPaint.</summary>
    public const string HalfTwinPaint = "rope-half-twin";

    /// <summary>An SVG paint. The chart copies it into each mark's fill unchanged.</summary>
    public static string Fill(Category category) => category switch
    {
        Category.Single => "var(--rope-single)",
        Category.Half => "var(--rope-half)",
        Category.Twin => "var(--rope-twin)",
        Category.HalfTwin => $"url(#{HalfTwinPaint})",
        Category.Triple => "var(--rope-triple)",
        _ => "black"
    };

    public static ChartShape Shape(Category category) =>
        category == Category.Triple ? ChartShape.Triangle : ChartShape.Circle;

    /// <summary>A triangle needs a larger box to look as big as a dot.</summary>
    public static double Size(Category category) => category == Category.Triple ? 13 : 10;

    /// <summary>Draws the rarer categories on top. The legend follows the same order.</summary>
    public static int Layer(Category category) => category switch
    {
        Category.Single => 0,
        Category.HalfTwin => 1,
        Category.Triple => 2,
        Category.Half => 3,
        _ => 4
    };
}
