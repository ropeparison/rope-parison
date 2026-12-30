using RopeParison.Protocol;

namespace RopeParison.GraphHelpers
{
    public class SeriesData
    {
        public required List<ChartPoint> DataSource { get; init; }

        public required string Name { get; init; }
        public required string XName { get; init; }
        public required string YName { get; init; }
        public string? Size { get; init; }
        public required string XAxisName { get; init; }
        public required string YAxisName { get; init; }
        public string? Fill { get; init; }
        public int Layer { get; init; }
        public double MarkSize { get; init; }
        public Syncfusion.Blazor.Charts.ChartShape Shape { get; init; } = Syncfusion.Blazor.Charts.ChartShape.Circle;
    }
}
