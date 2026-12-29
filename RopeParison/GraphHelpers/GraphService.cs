using RopeParison.Protocol;

namespace RopeParison.GraphHelpers;

public interface IGraphService
{
    Syncfusion.Blazor.Charts.ValueType GetAxisValueType(RopePropertyInformationType type);
    ChartPoint CreatePoint(RopeDto rope, RopePropertyInformationDto x, RopePropertyInformationDto y, RopePropertyInformationDto? bubble = null);
}

public class GraphService : IGraphService
{
    public Syncfusion.Blazor.Charts.ValueType GetAxisValueType(RopePropertyInformationType type) =>
        type == RopePropertyInformationType.String ? Syncfusion.Blazor.Charts.ValueType.Category : Syncfusion.Blazor.Charts.ValueType.Double;

    public ChartPoint CreatePoint(RopeDto rope, RopePropertyInformationDto x, RopePropertyInformationDto y, RopePropertyInformationDto? bubble = null) =>
        ChartPointFactory.Create(rope, x, y, bubble);
}
