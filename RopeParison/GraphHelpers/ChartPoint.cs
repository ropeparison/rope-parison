using RopeParison.Protocol;

namespace RopeParison.GraphHelpers;

// Immutable client projection; never carries a mutable rope or EF entity.
public sealed record ChartPoint
{
    public int RopeId { get; init; }
    public string? Name { get; init; }
    public Category Category { get; init; }
    public string? XString { get; init; }
    public double? XDouble { get; init; }
    public string? YString { get; init; }
    public double? YDouble { get; init; }
    public string? BubbleSizeString { get; init; }
    public double? BubbleSizeDouble { get; init; }
    public string InformationText { get; init; } = "";
}
