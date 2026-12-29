using RopeParison.Logic.Protocol.Validators;
using RopeParison.Logic.Services;
using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public sealed class CategoryPolicyTests
{
    // Expected requirements are independent of the production policy.
    [Theory]
    [InlineData(Category.Single, "ImpactForce80kgOneStrand,StaticElongation80kgOneStrand,DynamicElongation80kgOneStrand,DropsBeforeBreak80kgOneStrand")]
    [InlineData(Category.Half, "ImpactForce55kgOneStrand,StaticElongation80kgOneStrand,DynamicElongation55kgOneStrand,DropsBeforeBreak55kgOneStrand")]
    [InlineData(Category.Twin, "ImpactForce80kgTwoStrand,StaticElongation80kgTwoStrand,DynamicElongation80kgTwoStrand,DropsBeforeBreak80kgTwoStrand")]
    [InlineData(Category.HalfTwin, "ImpactForce55kgOneStrand,ImpactForce80kgTwoStrand,StaticElongation80kgOneStrand,StaticElongation80kgTwoStrand,DynamicElongation55kgOneStrand,DynamicElongation80kgTwoStrand,DropsBeforeBreak55kgOneStrand,DropsBeforeBreak80kgTwoStrand")]
    [InlineData(Category.Triple, "ImpactForce55kgOneStrand,ImpactForce80kgOneStrand,ImpactForce80kgTwoStrand,StaticElongation80kgOneStrand,StaticElongation80kgTwoStrand,DynamicElongation55kgOneStrand,DynamicElongation80kgOneStrand,DynamicElongation80kgTwoStrand,DropsBeforeBreak55kgOneStrand,DropsBeforeBreak80kgOneStrand,DropsBeforeBreak80kgTwoStrand")]
    public async Task Metadata_form_checks_validation_and_normalization_share_the_required_fields(Category category, string expectedNames)
    {
        var expected = expectedNames.Split(',').ToHashSet();
        var fields = typeof(RopeDto).GetProperties().Where(p => p.Name.StartsWith("ImpactForce") || p.Name.StartsWith("StaticElongation") || p.Name.StartsWith("DynamicElongation") || p.Name.StartsWith("DropsBeforeBreak")).ToArray();
        var service = TestFixture.Service(new());
        var categories = new CategoryService();
        var validator = new RopeDtoValidator(service);
        var rope = TestFixture.Rope();
        rope.Category = category.ToDto();
        foreach (var field in fields) field.SetValue(rope, field.PropertyType == typeof(int?) ? (object)6 : 8d);
        Assert.True((await validator.ValidateAsync(rope)).IsValid);
        Assert.Equal(expected.Order(), rope.Category.ApplicableMeasurements.Select(m => m.ToString()).Order());
        Assert.Equal(expected.Order(), categories.GetAllCategorys().Single(c => c.Category == category).ApplicableMeasurements.Select(m => m.ToString()).Order());

        foreach (var field in fields)
        {
            var value = field.GetValue(rope);
            field.SetValue(rope, null);
            Assert.Equal(expected.Contains(field.Name), (await validator.ValidateAsync(rope)).Errors.Any(e => e.PropertyName == field.Name));
            field.SetValue(rope, value);
            var formCheck = typeof(CategoryService).GetMethod("Has_" + field.Name)!;
            Assert.Equal(expected.Contains(field.Name), (bool)formCheck.Invoke(categories, new object[] { rope })!);
        }

        service.SetRopeValuesNullBasedOnCategory(rope);
        foreach (var field in fields) Assert.Equal(expected.Contains(field.Name), field.GetValue(rope) != null);
        Assert.Equal(10, rope.Diameter); // Category normalization preserves common measurements.
        Assert.Equal(36, rope.SheathPercentage);
    }

    [Fact]
    public async Task Missing_or_unknown_categories_do_not_enable_measurements()
    {
        Assert.Empty(CategoryRules.GetApplicableMeasurements(null));
        Assert.Empty(CategoryRules.GetApplicableMeasurements((Category)999));
        Assert.False(CategoryRules.Supports(null, RopeProperty.StaticElongation80kgOneStrand));
        Assert.False(new CategoryService().Has_DropsBeforeBreak80kgOneStrand(null!));
        Assert.False(CategoryRules.Supports((Category)999, RopeProperty.ImpactForce80kgOneStrand));
        var rope = TestFixture.Rope();
        Assert.NotNull(rope.Category);
        rope.Category.Category = (Category)999;
        Assert.Contains((await new RopeDtoValidator(TestFixture.Service(new())).ValidateAsync(rope)).Errors, e => e.PropertyName == "Category");
    }
}
