namespace RopeParison.Logic.Calculations;

public readonly record struct RopeMeasurements(
    double DiameterMillimetres,
    double MassGramsPerMetre,
    double? SheathPercentage);

// Areas are mm², diameters/thickness are mm, and density is g/mm³.
public sealed record RopeCalculatedValues(
    double Area,
    double? SheathArea,
    double? CoreArea,
    double? CoreDiameter,
    double? SheathThickness,
    double Density);

public static class RopeCalculator
{
    public static RopeCalculatedValues Calculate(RopeMeasurements measurements)
    {
        PositiveFinite(measurements.DiameterMillimetres, nameof(measurements.DiameterMillimetres));
        PositiveFinite(measurements.MassGramsPerMetre, nameof(measurements.MassGramsPerMetre));
        if (measurements.SheathPercentage is double percentage &&
            (!double.IsFinite(percentage) || percentage <= 0 || percentage >= 100))
            throw new ArgumentOutOfRangeException(nameof(measurements.SheathPercentage), "Sheath percentage must be between 0 and 100, exclusive.");

        var area = Math.PI * Math.Pow(measurements.DiameterMillimetres / 2, 2);
        PositiveFinite(area, nameof(measurements.DiameterMillimetres));
        var density = measurements.MassGramsPerMetre / (area * 1000);
        PositiveFinite(density, nameof(measurements.MassGramsPerMetre));

        double? sheathArea = null, coreArea = null, coreDiameter = null, thickness = null;
        if (measurements.SheathPercentage.HasValue)
        {
            // Preserve the existing assumption that mass percentage is area fraction.
            sheathArea = area * measurements.SheathPercentage.Value / 100;
            coreArea = area * (1 - measurements.SheathPercentage.Value / 100);
            coreDiameter = Math.Sqrt(coreArea.Value / Math.PI) * 2;
            thickness = (measurements.DiameterMillimetres - coreDiameter.Value) / 2;
            if (!double.IsFinite(sheathArea.Value) || !double.IsFinite(coreArea.Value) ||
                !double.IsFinite(coreDiameter.Value) || !double.IsFinite(thickness.Value))
                throw new ArgumentOutOfRangeException(nameof(measurements), "Measurements exceed the supported numeric range.");
        }
        return new(area, sheathArea, coreArea, coreDiameter, thickness, density);
    }

    private static void PositiveFinite(double value, string parameter)
    {
        if (!double.IsFinite(value) || value <= 0)
            throw new ArgumentOutOfRangeException(parameter, "Measurements must be positive, finite and within the supported numeric range.");
    }
}
