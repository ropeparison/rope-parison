namespace RopeParison.Protocol.Http.V1;

// Complete editable values, not a patch. Missing nullable measurements mean null.
public sealed record RopeValues
{
    public required string Name { get; init; }
    public required int BrandId { get; init; }
    public required ApiCategory Category { get; init; }
    public required double DiameterMm { get; init; }
    public required double MassPerMetreGrams { get; init; }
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

public sealed record CreateRopeSubmissionRequest
{
    public required RopeValues Values { get; init; }
}

public sealed record EditRopeSubmissionRequest
{
    public required string ExpectedVersion { get; init; }
    public required RopeValues Values { get; init; }
}

public sealed record SubmissionAcceptedResponse(bool Changed);
