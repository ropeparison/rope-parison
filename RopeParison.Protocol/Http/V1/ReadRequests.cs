namespace RopeParison.Protocol.Http.V1;

public sealed record RopeSelection
{
    public IReadOnlyList<int>? RopeIds { get; init; }
    public IReadOnlyList<int>? BrandIds { get; init; }
    public IReadOnlyList<ApiCategory>? Categories { get; init; }
    public double? DiameterMinMm { get; init; }
    public double? DiameterMaxMm { get; init; }
    public double? MassMinGramsPerMetre { get; init; }
    public double? MassMaxGramsPerMetre { get; init; }
    public double? SheathPercentageMin { get; init; }
    public double? SheathPercentageMax { get; init; }
    public bool IncludeUnverified { get; init; }
}

public sealed record RopeSortRequest
{
    public required string Field { get; init; }
    public bool Descending { get; init; }
}

public sealed record RopePageRequest
{
    public RopeSelection Selection { get; init; } = new();
    public int Skip { get; init; }
    public int Take { get; init; } = 50;
    public IReadOnlyList<RopeSortRequest> Sorts { get; init; } = Array.Empty<RopeSortRequest>();
}

public sealed record RopeSeriesRequest
{
    public RopeSelection Selection { get; init; } = new();
}
