using System.Text.Json;
using RopeParison.GraphHelpers;
using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed class ChartProjectionTests
{
    private readonly RopePropertyInformationsDto attributes = new();

    [Fact]
    public void Separate_charts_can_project_the_same_rope_without_mutating_shared_data()
    {
        var rope = TestFixture.Rope();
        var snapshot = JsonSerializer.Serialize(rope);
        var scatter = ChartPointFactory.Create(rope, attributes.Diameter, attributes.MassPerUnitLength);
        var bubble = ChartPointFactory.Create(rope, attributes.Name, attributes.StaticElongation80kgOneStrand, attributes.DropsBeforeBreak80kgOneStrand);
        Assert.Equal(10, scatter.XDouble);
        Assert.Equal(60, scatter.YDouble);
        Assert.Equal("Test rope", bubble.XString);
        Assert.Null(bubble.XDouble);
        Assert.Equal(8, bubble.YDouble);
        Assert.Equal(6, bubble.BubbleSizeDouble);
        Assert.Equal(snapshot, JsonSerializer.Serialize(rope));
        rope.Name = "Later edit";
        rope.Diameter = 12;
        Assert.Equal("Test rope", scatter.Name);
        Assert.Equal(10, scatter.XDouble);
        Assert.Equal("Test rope", PointData.GetPointData(bubble.InformationText).Name);
    }

    [Fact]
    public void Nested_and_integer_attributes_preserve_tooltip_values_and_units()
    {
        var rope = TestFixture.Rope();
        rope.RopeCalculatedParameterSet.SheathThickness = 0.75;
        var point = ChartPointFactory.Create(rope, attributes.Brand, attributes.RoCaPaSePrIn.SheathThickness, attributes.DropsBeforeBreak80kgOneStrand);
        var tooltip = PointData.GetPointData(point.InformationText);
        Assert.Equal("Test brand", point.XString);
        Assert.Equal(0.75, point.YDouble);
        Assert.Equal("6", point.BubbleSizeString);
        Assert.Equal(attributes.RoCaPaSePrIn.SheathThickness.Unit, tooltip.YAxisUnit);
        Assert.Equal(0.75.ToString("#0.0"), tooltip.YAxisValue);
        Assert.True(tooltip.IsBubble);
    }

    [Fact]
    public void Missing_values_stay_missing_and_each_new_projection_clears_unused_bubble_state()
    {
        var rope = TestFixture.Rope();
        rope.RopeCalculatedParameterSet = null!;
        rope.SheathPercentage = null;
        var point = ChartPointFactory.Create(rope, attributes.Name, attributes.RoCaPaSePrIn.Area, attributes.SheathPercentage);
        Assert.Null(point.YDouble);
        Assert.Null(point.YString);
        Assert.Null(point.BubbleSizeDouble);
        var scatter = ChartPointFactory.Create(rope, attributes.Name, attributes.Diameter);
        Assert.Null(scatter.BubbleSizeString);
        Assert.False(PointData.GetPointData(scatter.InformationText).IsBubble);
    }

    [Fact]
    public void Tooltip_json_handles_delimiters_quotes_and_unicode_in_names()
    {
        var rope = TestFixture.Rope();
        rope.Name = "Rope ::: \"é\"";
        var point = ChartPointFactory.Create(rope, attributes.Name, attributes.Diameter);
        Assert.Equal(rope.Name, PointData.GetPointData(point.InformationText).Name);
    }

    [Fact]
    public void Serialized_rope_contract_has_no_chart_fields()
    {
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(TestFixture.Rope()));
        foreach (var field in new[] { "XDouble", "XString", "YDouble", "YString", "BubbleSizeDouble", "BubbleSizeString", "InformationText" })
            Assert.False(json.RootElement.TryGetProperty(field, out _));
        Assert.True(json.RootElement.TryGetProperty("RowVersion", out _));
    }
}
