using RopeParison.Logic.Calculations;
using Xunit;

namespace RopeParison.Tests;

public sealed class PureCalculatorTests
{
    [Fact]
    public void Known_dimensions_give_expected_geometry_radial_thickness_and_density_units()
    {
        var result = RopeCalculator.Calculate(new(10, 60, 36));
        Assert.Equal(25 * Math.PI, result.Area, 10);
        Assert.Equal(9 * Math.PI, result.SheathArea!.Value, 10);
        Assert.Equal(16 * Math.PI, result.CoreArea!.Value, 10);
        Assert.Equal(8, result.CoreDiameter!.Value, 10);
        Assert.Equal(1, result.SheathThickness!.Value, 10);
        // 60 g/m is 0.06 g/mm, spread across 25π mm².
        Assert.Equal(0.06 / (25 * Math.PI), result.Density, 10);
    }

    [Fact]
    public void Optional_sheath_values_do_not_leak_between_independent_calculations()
    {
        var inputs = new RopeMeasurements(10, 60, 36);
        var withSheath = RopeCalculator.Calculate(inputs);
        var withoutSheath = RopeCalculator.Calculate(inputs with { SheathPercentage = null });
        Assert.Null(withoutSheath.SheathArea);
        Assert.Null(withoutSheath.CoreArea);
        Assert.Null(withoutSheath.CoreDiameter);
        Assert.Null(withoutSheath.SheathThickness);
        Assert.Equal(withSheath.Area, withoutSheath.Area);
        Assert.Equal(withSheath.Density, withoutSheath.Density);
        Assert.Equal(36, inputs.SheathPercentage);
        Assert.Equal(1, withSheath.SheathThickness);
        Assert.Equal(withSheath, RopeCalculator.Calculate(inputs));
    }

    [Fact]
    public void Doubling_diameter_scales_area_and_thickness_and_reduces_density()
    {
        var small = RopeCalculator.Calculate(new(10, 60, 36));
        var large = RopeCalculator.Calculate(new(20, 60, 36));
        Assert.Equal(small.Area * 4, large.Area, 10);
        Assert.Equal(small.CoreDiameter!.Value * 2, large.CoreDiameter!.Value, 10);
        Assert.Equal(small.SheathThickness!.Value * 2, large.SheathThickness!.Value, 10);
        Assert.Equal(small.Density / 4, large.Density, 10);
    }

    [Theory]
    [InlineData(9.5, 35)]
    [InlineData(7.8, 50)]
    [InlineData(11, 60)]
    public void Areas_partition_the_cross_section_and_core_plus_two_sheaths_spans_the_diameter(double diameter, double percentage)
    {
        var result = RopeCalculator.Calculate(new(diameter, 62, percentage));
        Assert.Equal(result.Area, result.SheathArea!.Value + result.CoreArea!.Value, 10);
        Assert.Equal(diameter, result.CoreDiameter!.Value + 2 * result.SheathThickness!.Value, 10);
        Assert.InRange(result.CoreDiameter.Value, 0, diameter);
        Assert.InRange(result.SheathThickness.Value, 0, diameter / 2);
    }

    [Theory]
    [InlineData("DiameterMillimetres", 0)]
    [InlineData("DiameterMillimetres", -1)]
    [InlineData("DiameterMillimetres", double.NaN)]
    [InlineData("DiameterMillimetres", double.PositiveInfinity)]
    [InlineData("MassGramsPerMetre", 0)]
    [InlineData("MassGramsPerMetre", -1)]
    [InlineData("MassGramsPerMetre", double.NaN)]
    [InlineData("MassGramsPerMetre", double.PositiveInfinity)]
    [InlineData("SheathPercentage", 0)]
    [InlineData("SheathPercentage", -1)]
    [InlineData("SheathPercentage", 100)]
    [InlineData("SheathPercentage", 150)]
    [InlineData("SheathPercentage", double.NaN)]
    [InlineData("SheathPercentage", double.PositiveInfinity)]
    public void Invalid_measurements_are_rejected_without_returning_invalid_results(string field, double value)
    {
        var input = new RopeMeasurements(10, 60, 36);
        input = field switch
        {
            "DiameterMillimetres" => input with { DiameterMillimetres = value },
            "MassGramsPerMetre" => input with { MassGramsPerMetre = value },
            _ => input with { SheathPercentage = value }
        };
        Assert.Equal(field, Assert.Throws<ArgumentOutOfRangeException>(() => RopeCalculator.Calculate(input)).ParamName);
    }

    [Theory]
    [InlineData(1e200, 60)]
    [InlineData(double.Epsilon, 60)]
    [InlineData(1e-100, double.MaxValue)]
    public void Overflow_or_underflow_is_rejected_even_when_inputs_are_finite(double diameter, double mass)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RopeCalculator.Calculate(new(diameter, mass, null)));
    }

    [Fact]
    public void Service_adapter_preserves_calculation_record_identity_and_source_measurements()
    {
        var rope = TestFixture.Rope();
        var existing = rope.RopeCalculatedParameterSet;
        existing.RopeCalculatedParameterSetId = 42;
        existing.RopeID = rope.RopeId;
        TestFixture.Service(new()).UpdateRopeCalculatedParameterSet(rope);
        Assert.Same(existing, rope.RopeCalculatedParameterSet);
        Assert.Equal(42, existing.RopeCalculatedParameterSetId);
        Assert.Equal(rope.RopeId, existing.RopeID);
        Assert.Equal(10, rope.Diameter);
        Assert.Equal(60, rope.MassPerUnitLength);
        Assert.Equal(36, rope.SheathPercentage);
        Assert.Equal(1, existing.SheathThickness);
    }

    [Fact]
    public void Service_adapter_creates_a_missing_target_after_successful_calculation()
    {
        var rope = TestFixture.Rope();
        rope.RopeCalculatedParameterSet = null!;
        TestFixture.Service(new()).UpdateRopeCalculatedParameterSet(rope);
        Assert.Equal(rope.RopeId, rope.RopeCalculatedParameterSet.RopeID);
        Assert.Equal(1, rope.RopeCalculatedParameterSet.SheathThickness);
    }

    [Fact]
    public async Task Unsupported_numeric_range_never_reaches_persistence_or_partially_updates_calculations()
    {
        var data = new RecordingRopeDataService();
        var rope = TestFixture.Rope();
        rope.Diameter = 1e200;
        rope.RopeCalculatedParameterSet.Area = 123;
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => TestFixture.Service(data).AddRopeAsync(rope));
        Assert.Null(data.Added);
        Assert.Equal(123, rope.RopeCalculatedParameterSet.Area);
    }
}
