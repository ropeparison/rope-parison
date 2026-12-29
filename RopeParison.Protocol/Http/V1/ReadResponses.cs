namespace RopeParison.Protocol.Http.V1;

public sealed record BrandResponse(int Id, string Name);

public sealed record RopeResponse(int Id, string Version, BrandResponse Brand, bool Verified,
    RopeReadValues Values, CalculatedMeasurementsResponse Calculated);

// Separate from write values so server-owned read fields cannot become writable.
public sealed record RopeReadValues
{
    public string Name { get; init; } = "";
    public ApiCategory Category { get; init; }
    public double DiameterMm { get; init; }
    public double MassPerMetreGrams { get; init; }
    public double? SheathPercentage { get; init; }
    public double? SheathSlippage { get; init; }
    public double? ImpactForce55kgOneStrandKn { get; init; }
    public double? ImpactForce80kgOneStrandKn { get; init; }
    public double? ImpactForce80kgTwoStrandKn { get; init; }
    public double? StaticElongation80kgOneStrandPercentage { get; init; }
    public double? StaticElongation80kgTwoStrandPercentage { get; init; }
    public double? DynamicElongation55kgOneStrandPercentage { get; init; }
    public double? DynamicElongation80kgOneStrandPercentage { get; init; }
    public double? DynamicElongation80kgTwoStrandPercentage { get; init; }
    public int? DropsBeforeBreak55kgOneStrand { get; init; }
    public int? DropsBeforeBreak80kgOneStrand { get; init; }
    public int? DropsBeforeBreak80kgTwoStrand { get; init; }
}

public sealed record CalculatedMeasurementsResponse(double? AreaMm2, double? SheathAreaMm2,
    double? CoreAreaMm2, double? CoreDiameterMm, double? RadialSheathThicknessMm, double? DensityGramsPerMm3);

public sealed record RopePageResponse(IReadOnlyList<RopeResponse> Items, int TotalCount, int Skip, int Take);
public sealed record RopeSeriesResponse(IReadOnlyList<RopeResponse> Items);
public sealed record RopeOptionResponse(int Id, string Name);
