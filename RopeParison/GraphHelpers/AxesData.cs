using Syncfusion.Blazor.Charts;

namespace RopeParison.GraphHelpers
{
    public class AxesData
    {
        public required string Name { get; init; }
        public Syncfusion.Blazor.Charts.ValueType ValueType { get; set; }
        public required string Title { get; init; }
        public ChartRangePadding RangePadding { get; set; }
    }
}
