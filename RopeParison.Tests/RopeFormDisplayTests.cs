using RopeParison.Forms;
using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed class RopeFormDisplayTests
{
    [Fact]
    public void Proposal_is_a_deep_copy_that_preserves_concurrency_and_original_values()
    {
        var current = TestFixture.Rope();
        current.RowVersion = new byte[] { 1, 2, 3 };
        current.RopeEditSuggestions.Add(new() { RopeEditSuggestionId = 9, RopeProperty = RopeProperty.Name, Name = "Pending", SubmissionId = Guid.NewGuid() });
        var proposal = RopeFormDisplay.CreateProposal(current);
        Assert.Equal(current.RopeId, proposal.RopeId);
        Assert.Equal(current.RowVersion, proposal.RowVersion);
        Assert.Equal(current.RopeEditSuggestions[0].SubmissionId, proposal.RopeEditSuggestions[0].SubmissionId);
        proposal.RowVersion[0] = 8;
        Assert.NotNull(proposal.Brand);
        proposal.Brand.Name = "Proposed brand";
        proposal.Category = Category.Twin.ToDto();
        proposal.RopeEditSuggestions[0].Name = "Changed draft";
        proposal.RopeCalculatedParameterSet.Area = 123;
        Assert.Equal(1, current.RowVersion[0]);
        Assert.Equal("Test brand", current.Brand?.Name);
        Assert.Equal(Category.Single, current.Category?.Category);
        Assert.Equal("Pending", current.RopeEditSuggestions[0].Name);
        Assert.NotEqual(123, current.RopeCalculatedParameterSet.Area);
    }

    [Theory]
    [InlineData(Category.Single, 11)]
    [InlineData(Category.Half, 11)]
    [InlineData(Category.Twin, 11)]
    [InlineData(Category.HalfTwin, 15)]
    [InlineData(Category.Triple, 18)]
    public void Readonly_details_show_only_the_selected_category_measurements(Category category, int count)
    {
        var rope = TestFixture.Rope();
        rope.Category = category.ToDto();
        var fields = RopeFormDisplay.Fields(rope).ToArray();
        Assert.Equal(count, fields.Length);
        Assert.DoesNotContain(fields, f => f.LogicalName.StartsWith("RopeCalculatedParameterSet."));
        Assert.Contains(fields, f => f.LogicalName == "SheathSlippage");
    }

    [Fact]
    public void Missing_optional_values_and_identity_are_displayed_without_errors()
    {
        var rope = new RopeDto();
        Assert.Equal("Not specified", RopeFormDisplay.Value(rope, "Brand.Name"));
        Assert.Equal("Not specified", RopeFormDisplay.Value(rope, "Category.Name"));
        Assert.Equal("Not specified", RopeFormDisplay.Value(rope, "SheathPercentage"));
        Assert.Equal(7, RopeFormDisplay.Fields(rope).Count());
    }

    [Fact]
    public void Submission_values_preserve_identity_names_and_clear_proposals()
    {
        var rope = TestFixture.Rope();
        var brand = new RopeEditSuggestionDto { RopeProperty = RopeProperty.Brand, Brand = new() { BrandId = 2, Name = "Other brand" } };
        var category = new RopeEditSuggestionDto { RopeProperty = RopeProperty.Category, Category = Category.HalfTwin.ToDto() };
        var clear = new RopeEditSuggestionDto { RopeProperty = RopeProperty.SheathPercentage, SheathPercentage = null };
        Assert.Equal("Brand", RopeFormDisplay.Label(brand));
        Assert.Equal("Test brand", RopeFormDisplay.CurrentValue(rope, brand));
        Assert.Equal("Other brand", RopeFormDisplay.ProposedValue(brand));
        Assert.Equal("Single", RopeFormDisplay.CurrentValue(rope, category));
        Assert.Equal(category.Category.DisplayName, RopeFormDisplay.ProposedValue(category));
        Assert.Equal("36", RopeFormDisplay.CurrentValue(rope, clear));
        Assert.Equal("Not specified", RopeFormDisplay.ProposedValue(clear));
    }

    [Fact]
    public void Category_change_in_proposal_does_not_change_current_details()
    {
        var rope = TestFixture.Rope();
        var proposal = RopeFormDisplay.CreateProposal(rope);
        proposal.Category = Category.Twin.ToDto();
        Assert.Contains(RopeFormDisplay.Fields(rope), f => f.LogicalName == "ImpactForce80kgOneStrand");
        Assert.DoesNotContain(RopeFormDisplay.Fields(proposal), f => f.LogicalName == "ImpactForce80kgOneStrand");
        Assert.Contains(RopeFormDisplay.Fields(proposal), f => f.LogicalName == "ImpactForce80kgTwoStrand");
    }
}
