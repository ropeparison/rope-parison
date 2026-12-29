using RopeParison.Sharing;
using RopeParison.Protocol;
using Xunit;
namespace RopeParison.Tests;
public class ComparisonUrlTests
{
    [Fact] public void FullViewRoundTripsWithoutSnapshottingData()
    {
        var original = new ComparisonView { Filter = new() { RopeIds = new() { 12, 45 }, IncludeUnverified = true }, X = "Name", Y = "Diameter", Size = "MassPerUnitLength", Lines = ["Diameter", "SheathPercentage", "", ""], Labels = false, Advanced = true, TableFilters = [new("Diameter", "GreaterThan", "9.5", "and", false)], VisibleFields = ["Name", "Category.DisplayName"], Sorts = [new("Name", true)] };
        original.Columns.ShowExtraPhysicalProperties = true;
        var uri = ComparisonUrl.Write("https://example.test/bubble#old", original);
        var restored = ComparisonUrl.Read(uri, out var warning);
        Assert.Null(warning); Assert.Equal(new[] {12,45}, restored.Filter.RopeIds);
        Assert.Equal("Diameter", restored.Y); Assert.Equal("MassPerUnitLength", restored.Size);
        Assert.Equal(original.Lines, restored.Lines); Assert.False(restored.Labels);
        Assert.True(restored.Advanced); Assert.True(restored.Columns.ShowExtraPhysicalProperties);
        Assert.Equal(original.TableFilters, restored.TableFilters);
        Assert.Equal(original.VisibleFields, restored.VisibleFields); Assert.Equal(original.Sorts, restored.Sorts);
        Assert.Equal(uri, ComparisonUrl.Write(uri, restored)); Assert.DoesNotContain("#", uri);
    }
    [Fact] public void OmittedAndExplicitEmptySelectionStayDifferent()
    {
        var filtered = ComparisonUrl.Read(ComparisonUrl.Write("https://example.test/ropes", new()), out _);
        Assert.Null(filtered.Filter.RopeIds); Assert.Equal(new[] {Category.Single}, filtered.Filter.Categorys);
        var empty = ComparisonUrl.Read(ComparisonUrl.Write("https://example.test/ropes", new() { Filter = new() { RopeIds = new() } }), out _);
        Assert.NotNull(empty.Filter.RopeIds); Assert.Empty(empty.Filter.RopeIds!);
    }
    [Theory]
    [InlineData("?filter={}") ]
    [InlineData("?v=2")]
    [InlineData("?v=1&v=1")]
    [InlineData("?v=1&filter=null")]
    [InlineData("?v=1&filter={bad}")]
    [InlineData("?v=1&x=Unknown")]
    [InlineData("?v=1&y=Name")]
    [InlineData("?v=1&labels=maybe")]
    [InlineData("?v=1&lines=null")]
    [InlineData("?v=1&columns=null")]
    [InlineData("?v=1&sort=[null]")]
    [InlineData("?v=1&where=null")]
    [InlineData("?v=1&where=[{\"Field\":\"Diameter\",\"Operator\":\"Equal\",\"Value\":\"NaN\",\"Predicate\":\"and\"}]")]
    [InlineData("?v=1&filter={\"RopeIds\":[-1]}")]
    [InlineData("?v=1&filter={\"Categorys\":[99]}")]
    [InlineData("?v=1&filter={\"DiameterMin\":11,\"DiameterMax\":7}")]
    public void MalformedLinksFallBackWithNotice(string query)
    {
        var restored = ComparisonUrl.Read("https://example.test/scatter" + query, out var warning);
        Assert.NotNull(warning); Assert.Null(restored.Filter.RopeIds); Assert.Null(restored.Y);
    }
    [Fact] public void BoundInputBeforeJsonParsing()
    {
        ComparisonUrl.Read("https://example.test/ropes?v=1&filter=" + new string('a', ComparisonUrl.MaxLength), out var warning);
        Assert.NotNull(warning);
        Assert.Throws<FormatException>(() => ComparisonUrl.Write("https://example.test/ropes", new() { Filter = new() { RopeIds = Enumerable.Range(1,501).ToList() } }));
    }
    [Fact] public void SeparateHistoryEntriesRestoreIndependentStates()
    {
        var first = ComparisonUrl.Write("https://example.test/scatter", new() {Y="Diameter"});
        var second = ComparisonUrl.Write(first, new() {Y="MassPerUnitLength", Labels=false});
        Assert.Equal("Diameter", ComparisonUrl.Read(first, out _).Y);
        Assert.Equal("MassPerUnitLength", ComparisonUrl.Read(second, out _).Y);
        Assert.True(ComparisonUrl.Read(first, out _).Labels);
    }
    [Fact] public void MultiValueColumnFiltersKeepOrWithinColumnAndBetweenColumns()
    {
        var filters = SharedTableFilters.ToQuery(new[] {new ViewFilter("Name", "Equal", "A", "and", false), new ViewFilter("Name", "Equal", "B", "or", false), new ViewFilter("Diameter", "GreaterThan", "9", "and", false)});
        Assert.Equal(2, filters.Count); Assert.Equal("or", filters[0].Condition);
        Assert.Equal(new[] {"A", "B"}, filters[0].Children!.Select(x => x.Value));
        Assert.Equal("and", filters[1].Condition); Assert.Equal("greaterthan", filters[1].Children![0].Operator);
    }


    [Theory]
    [InlineData("Name", "GreaterThan", "A")]
    [InlineData("Diameter", "Contains", "9")]
    [InlineData("Diameter", "LessThan", null)]
    [InlineData("DropsBeforeBreak80kgOneStrand", "Equal", "1.5")]
    [InlineData("DropsBeforeBreak80kgOneStrand", "Equal", "2147483648")]
    public void RejectsInvalidColumnOperations(string field, string op, string? value)
    {
        ViewFilter[] filters = [new(field, op, value, "and", false)];
        Assert.Throws<FormatException>(() => SharedTableFilters.Validate(filters));
    }

    [Fact]
    public void MixedConnectorsAreNeverSilentlyFlattened()
    {
        ViewFilter[] filters = [new("Name", "Equal", "A", "and", false),
            new("Name", "Equal", "B", "or", false), new("Name", "NotEqual", "C", "and", false)];
        Assert.Throws<FormatException>(() => SharedTableFilters.Validate(filters));
        Assert.Throws<FormatException>(() => SharedTableFilters.ToQuery(filters));
    }

    [Theory]
    [InlineData("v=1")]
    [InlineData("v=1&ropes=1192,1193")]
    [InlineData("v=1&ropes=none&unverified=1")]
    [InlineData("v=1&category=single,half&brand=12,15&diameter=9-10&weight=35-78&sheath=25.5-60")]
    [InlineData("v=1&category=none&diameter=all")]
    [InlineData("v=1&category=all&weight=all")]
    [InlineData("v=1&x=diameter&y=weight&size=sheath&labels=0")]
    [InlineData("v=1&lines=weight,,area,")]
    [InlineData("v=1&columns=name,category,brand&sort=weight-desc,name&toggle=extra,half")]
    public void PublicLinksAreStable(string query)
    {
        var uri = "https://example.test/ropes?" + query;
        var view = ComparisonUrl.Read(uri, out var warning);
        Assert.Null(warning);
        Assert.Equal(uri, ComparisonUrl.Write(uri, view));
    }

    [Fact]
    public void OriginalLocalLinksConvertToReadableLinks()
    {
        var view = ComparisonUrl.Read("https://example.test/ropes?v=1&filter={\"RopeIds\":[1192,1193]}", out var warning);
        Assert.Null(warning);
        Assert.Equal("https://example.test/ropes?v=1&ropes=1192,1193", ComparisonUrl.Write("https://example.test/ropes", view));
    }

    [Fact]
    public void EveryFieldHasAStablePublicName()
    {
        foreach (var field in new RopePropertyInformationsDto().All)
            Assert.Equal(field.LogicalName, ComparisonFields.Chart(ComparisonFields.Name(field.LogicalName!)));
    }

    [Theory]
    [InlineData("ropes=1&category=half")]
    [InlineData("ropes=2147483648")]
    [InlineData("ropes=1,,2")]
    [InlineData("category=invalid")]
    [InlineData("weight=90-50")]
    [InlineData("where=[null]")]
    [InlineData("sort=missing")]
    public void InvalidPublicParametersWarn(string query)
    {
        ComparisonUrl.Read("https://example.test/ropes?v=1&" + query, out var warning);
        Assert.NotNull(warning);
    }

    [Fact]
    public void ViewSwitchesKeepSelectionAndSeparateDisplaySettings()
    {
        var nav = new ComparisonNavigation();
        var table = new ComparisonView { Filter = new() { RopeIds = [42] }, Sorts = [new("Name", true)],
            TableFilters = [new("Name", "Contains", "A", "and", false)] };
        nav.Remember("https://example.test/", table);
        var graph = nav.Link("https://example.test/", table, "/scatter");
        Assert.Equal("https://example.test/scatter?v=1&ropes=42", graph);
        var chart = new ComparisonView { Filter = new() { RopeIds = [] }, Y = "Diameter" };
        nav.Remember(graph, chart);
        var restored = ComparisonUrl.Read(nav.Link(graph, chart, "/ropes"), out var warning);
        Assert.Null(warning);
        Assert.Empty(restored.Filter.RopeIds!);
        Assert.Equal(table.TableFilters, restored.TableFilters);
        Assert.Equal(table.Sorts, restored.Sorts);
        Assert.Null(restored.Y);
        Assert.Equal(42, Assert.Single(table.Filter.RopeIds!));
        nav.Reset();
        Assert.Equal("https://example.test/scatter?v=1", nav.Link("https://example.test/ropes", new(), "/scatter"));
    }
}
