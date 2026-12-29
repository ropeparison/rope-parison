using System.Text.Json;
using RopeParison.Display;
using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed class ColumnDisplayTests
{
    // Independent expected results, including the elongation shared by Single/Half.
    [Theory]
    [InlineData(false, false, false, "")]
    [InlineData(true, false, false, "80kgOneStrand")]
    [InlineData(false, true, false, "55kgOneStrand")]
    [InlineData(false, false, true, "80kgTwoStrand")]
    [InlineData(true, true, false, "55kgOneStrand,80kgOneStrand")]
    [InlineData(true, false, true, "80kgOneStrand,80kgTwoStrand")]
    [InlineData(false, true, true, "55kgOneStrand,80kgTwoStrand")]
    [InlineData(true, true, true, "55kgOneStrand,80kgOneStrand,80kgTwoStrand")]
    public void Selected_ratings_show_the_union_of_applicable_measurements(bool single, bool half, bool twin, string suffixes)
    {
        var columns = new RopeColumns(new() { SelectedSingle = single, SelectedHalf = half, SelectedTwin = twin });
        var expected = suffixes.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(s => new[] { "ImpactForce" + s, "DynamicElongation" + s, "DropsBeforeBreak" + s }).ToList();
        if (single || half) expected.Add("StaticElongation80kgOneStrand");
        if (twin) expected.Add("StaticElongation80kgTwoStrand");
        var actual = columns.All.Where(c => c.Visible).Select(c => c.Metadata.LogicalName)
            .Except(new[] { "Name", "Brand.Name", "Category.Name", "Diameter", "MassPerUnitLength", "SheathPercentage" });
        Assert.Equal(expected.Order(), actual.Order());
        Assert.Equal(6 + expected.Count, columns.VisibleColCount);
    }

    [Theory]
    [InlineData(nameof(ColumnVisibilitySettings.ShowId), 2)]
    [InlineData(nameof(ColumnVisibilitySettings.ShowCategory), 1)]
    [InlineData(nameof(ColumnVisibilitySettings.ShowBasic), 3)]
    [InlineData(nameof(ColumnVisibilitySettings.ShowImpactForce), 3)]
    [InlineData(nameof(ColumnVisibilitySettings.ShowStaticElongation), 2)]
    [InlineData(nameof(ColumnVisibilitySettings.ShowDynamicElongation), 3)]
    [InlineData(nameof(ColumnVisibilitySettings.ShowDropsBeforeBreak), 3)]
    [InlineData(nameof(ColumnVisibilitySettings.ShowExtraPhysicalProperties), 6)]
    public void Disabling_a_group_overrides_all_selected_ratings(string group, int hidden)
    {
        var settings = new ColumnVisibilitySettings { SelectedSingle = true, SelectedHalf = true, SelectedTwin = true, ShowExtraPhysicalProperties = true };
        Assert.Equal(23, new RopeColumns(settings).VisibleColCount);
        typeof(ColumnVisibilitySettings).GetProperty(group)!.SetValue(settings, false);
        Assert.Equal(23 - hidden, new RopeColumns(settings).VisibleColCount);
    }

    [Fact]
    public void Column_snapshots_and_shared_metadata_are_independent_of_later_settings()
    {
        var settings = new ColumnVisibilitySettings();
        var first = new RopeColumns(settings);
        var metadataBefore = JsonSerializer.Serialize(new RopePropertyInformationsDto());
        settings.SelectedSingle = false;
        settings.SelectedTwin = true;
        settings.ShowBasic = false;
        var second = new RopeColumns(settings);
        Assert.True(first.ImpactForce80kgOneStrand.Visible);
        Assert.False(first.ImpactForce80kgTwoStrand.Visible);
        Assert.True(first.Diameter.Visible);
        Assert.False(second.ImpactForce80kgOneStrand.Visible);
        Assert.True(second.ImpactForce80kgTwoStrand.Visible);
        Assert.False(second.Diameter.Visible);
        Assert.Same(first.Diameter.Metadata, second.Diameter.Metadata);
        Assert.Equal(metadataBefore, JsonSerializer.Serialize(new RopePropertyInformationsDto()));
    }

    [Fact]
    public void Measurement_contract_contains_no_client_visibility_or_formatting()
    {
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(new RopePropertyInformationsDto()));
        Assert.False(json.RootElement.TryGetProperty("VisibleColCount", out _));
        var diameter = json.RootElement.GetProperty("Diameter");
        foreach (var field in new[] { "Visible", "NameUnit", "Format" }) Assert.False(diameter.TryGetProperty(field, out _));
        Assert.Equal("mm", diameter.GetProperty("Unit").GetString());
        Assert.Equal("Diameter", diameter.GetProperty("LogicalName").GetString());
    }

    [Fact]
    public void Picker_metadata_preserves_order_nested_fields_and_numeric_types()
    {
        var metadata = new RopePropertyInformationsDto();
        Assert.Equal(24, metadata.All.Count);
        Assert.Equal(new[] { "Name", "Brand.Name", "Category.Name", "Diameter" }, metadata.All.Take(4).Select(m => m.LogicalName));
        Assert.Equal("RopeCalculatedParameterSet.Density", metadata.All.Last().LogicalName);
        Assert.Equal(21, metadata.All.Count(m => m.Type != RopePropertyInformationType.String));
        Assert.DoesNotContain(metadata.All, m => m.LogicalName == "RopeId");
    }

    [Fact]
    public void Client_formatting_preserves_headers_grid_precision_and_tooltip_rounding()
    {
        var metadata = new RopePropertyInformationsDto();
        Assert.Equal("Name", metadata.Name.Label());
        Assert.Equal("Diameter (mm)", metadata.Diameter.Label());
        Assert.Equal("Area (mm\u00B2)", metadata.RoCaPaSePrIn.Area.Label());
        Assert.Null(RopeDisplayFormatting.GridFormat(metadata.Diameter));
        Assert.Equal("##0.##", RopeDisplayFormatting.GridFormat(metadata.RoCaPaSePrIn.SheathThickness));
        Assert.Null(RopeDisplayFormatting.GridFormat(metadata.Brand));
        Assert.Equal("0.8", 0.75.ToString(RopeDisplayFormatting.TooltipFormat(metadata.RoCaPaSePrIn.SheathThickness), System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("6", 6d.ToString(RopeDisplayFormatting.TooltipFormat(metadata.DropsBeforeBreak80kgOneStrand)));
    }
}
