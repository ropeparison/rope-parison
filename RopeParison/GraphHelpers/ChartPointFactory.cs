using RopeParison.Display;
using RopeParison.Protocol;

namespace RopeParison.GraphHelpers;

public static class ChartPointFactory
{
    public static ChartPoint Create(RopeDto rope, RopePropertyInformationDto x, RopePropertyInformationDto y, RopePropertyInformationDto? bubble = null)
    {
        var (xNumber, xText) = Value(rope, x);
        var (yNumber, yText) = Value(rope, y);
        var (bubbleNumber, bubbleText) = bubble == null ? (null, (string?)null) : Value(rope, bubble);
        var information = new PointData
        {
            Name = rope.Name, Diameter = rope.Diameter.ToString("N1"), BrandName = rope.Brand?.Name,
            Category = rope.Category?.DisplayName,
            XAxisName = x.Name, XAxisValue = xText, XAxisUnit = x.Unit,
            YAxisName = y.Name, YAxisValue = yText, YAxisUnit = y.Unit,
            IsBubble = bubble != null, BubbleSizeName = bubble?.Name,
            BubbleSizeValue = bubbleText, BubbleSizeUnit = bubble?.Unit
        };
        return new ChartPoint
        {
            RopeId = rope.RopeId, Name = rope.Name, Category = rope.Category?.Category ?? default,
            XDouble = xNumber, XString = xText, YDouble = yNumber, YString = yText,
            BubbleSizeDouble = bubbleNumber, BubbleSizeString = bubbleText,
            InformationText = information.GetPointDataJson()
        };
    }

    private static (double? Number, string? Text) Value(RopeDto rope, RopePropertyInformationDto attribute)
    {
        object? value = rope;
        foreach (var part in (attribute.LogicalName ?? "").Split('.'))
            value = value?.GetType().GetProperty(part)?.GetValue(value);
        if (attribute.Type == RopePropertyInformationType.String) return (null, value as string);
        double? number = value switch { double d when double.IsFinite(d) => d, int i => i, _ => null };
        return (number, number?.ToString(RopeDisplayFormatting.TooltipFormat(attribute)));
    }
}
