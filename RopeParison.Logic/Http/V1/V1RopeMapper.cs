using System.Text.Json;
using RopeParison.Protocol;
using RopeParison.Protocol.Http.V1;

namespace RopeParison.Logic.Http.V1;

public static class V1RopeMapper
{
    public static RopeResponse Read(RopeDto rope)
    {
        ArgumentNullException.ThrowIfNull(rope.Brand);
        ArgumentNullException.ThrowIfNull(rope.Category);
        var c = rope.RopeCalculatedParameterSet;
        return new(rope.RopeId, VersionToken.Encode(rope.RowVersion), new(rope.Brand.BrandId, rope.Brand.Name ?? ""), rope.Verified,
            new RopeReadValues
            {
                Name = rope.Name ?? "", Category = V1Fields.FromInternal(rope.Category.Category),
                DiameterMm = rope.Diameter,
                MassPerMetreGrams = rope.MassPerUnitLength,
                SheathPercentage = rope.SheathPercentage,
                SheathSlippage = rope.SheathSlippage,
                ImpactForce55kgOneStrandKn = rope.ImpactForce55kgOneStrand,
                ImpactForce80kgOneStrandKn = rope.ImpactForce80kgOneStrand,
                ImpactForce80kgTwoStrandKn = rope.ImpactForce80kgTwoStrand,
                StaticElongation80kgOneStrandPercentage = rope.StaticElongation80kgOneStrand,
                StaticElongation80kgTwoStrandPercentage = rope.StaticElongation80kgTwoStrand,
                DynamicElongation55kgOneStrandPercentage = rope.DynamicElongation55kgOneStrand,
                DynamicElongation80kgOneStrandPercentage = rope.DynamicElongation80kgOneStrand,
                DynamicElongation80kgTwoStrandPercentage = rope.DynamicElongation80kgTwoStrand,
                DropsBeforeBreak55kgOneStrand = rope.DropsBeforeBreak55kgOneStrand,
                DropsBeforeBreak80kgOneStrand = rope.DropsBeforeBreak80kgOneStrand,
                DropsBeforeBreak80kgTwoStrand = rope.DropsBeforeBreak80kgTwoStrand,
            }, new(c?.Area, c?.SheathArea, c?.CoreArea, c?.CoreDiameter, c?.SheathThickness, c?.Density));
    }

    public static RopeDto Create(CreateRopeSubmissionRequest request, BrandDto resolvedBrand) => Values(request.Values, resolvedBrand);

    public static RopeDto Proposal(EditRopeSubmissionRequest request, RopeDto current, BrandDto resolvedBrand)
    {
        var expected = VersionToken.Decode(request.ExpectedVersion);
        if (!current.RowVersion.SequenceEqual(expected)) throw new RopeConflictException();
        var proposal = Values(request.Values, resolvedBrand);
        proposal.RopeId = current.RopeId;
        proposal.RowVersion = expected;
        return proposal;
    }

    private static RopeDto Values(RopeValues values, BrandDto brand)
    {
        if (values == null) throw new ApiContractException("values", "Provide complete editable values.");
        if (values.BrandId <= 0 || brand == null || brand.BrandId != values.BrandId)
            throw new ApiContractException("values.brandId", "Select an existing brand.");
        return new RopeDto
        {
            Name = values.Name, Brand = new() { BrandId = brand.BrandId, Name = brand.Name },
            Category = V1Fields.ToInternal(values.Category).ToDto(),
            Diameter = values.DiameterMm,
            MassPerUnitLength = values.MassPerMetreGrams,
            SheathPercentage = values.SheathPercentage,
            SheathSlippage = values.SheathSlippage,
            ImpactForce55kgOneStrand = values.ImpactForce55kgOneStrandKn,
            ImpactForce80kgOneStrand = values.ImpactForce80kgOneStrandKn,
            ImpactForce80kgTwoStrand = values.ImpactForce80kgTwoStrandKn,
            StaticElongation80kgOneStrand = values.StaticElongation80kgOneStrandPercentage,
            StaticElongation80kgTwoStrand = values.StaticElongation80kgTwoStrandPercentage,
            DynamicElongation55kgOneStrand = values.DynamicElongation55kgOneStrandPercentage,
            DynamicElongation80kgOneStrand = values.DynamicElongation80kgOneStrandPercentage,
            DynamicElongation80kgTwoStrand = values.DynamicElongation80kgTwoStrandPercentage,
            DropsBeforeBreak55kgOneStrand = values.DropsBeforeBreak55kgOneStrand,
            DropsBeforeBreak80kgOneStrand = values.DropsBeforeBreak80kgOneStrand,
            DropsBeforeBreak80kgTwoStrand = values.DropsBeforeBreak80kgTwoStrand,
        };
    }

    public static ModerationRopeResponse Moderate(RopeDto rope)
    {
        if (rope.RopeEditSuggestions.Count > V1Limits.MaximumSubmissionChanges) throw new RopeReadLimitException();
        var groups = rope.RopeEditSuggestions.GroupBy(s => s.SubmissionId?.ToString() ?? $"legacy-{s.RopeEditSuggestionId}")
            .OrderBy(g => g.Min(s => s.RopeEditSuggestionId)).Select(g =>
            {
                var first = g.OrderBy(s => s.RopeEditSuggestionId).First();
                var changes = g.OrderBy(s => s.RopeProperty).Select(s => new SubmissionChangeResponse(V1Fields.ForProperty(s.RopeProperty),
                    JsonSerializer.SerializeToElement(Current(rope, s.RopeProperty)), JsonSerializer.SerializeToElement(Proposed(s)))).ToArray();
                return new SubmissionResponse(first.RopeEditSuggestionId, first.SubmissionId, rope.RopeId, VersionToken.Encode(rope.RowVersion), Array.AsReadOnly(changes));
            }).ToArray();
        return new(Read(rope), Array.AsReadOnly(groups));
    }

    public static ModerationPageResponse ModerationPage(RopePageDto page, int skip, int take)
    {
        _ = V1ReadMapper.Page(new() { Skip = skip, Take = take });
        if (page.Items.Count > take || page.Items.Sum(r => (long)r.RopeEditSuggestions.Count) > V1Limits.MaximumSubmissionChanges)
            throw new RopeReadLimitException();
        return new(Array.AsReadOnly(page.Items.Select(Moderate).ToArray()), page.TotalCount, skip, take);
    }

    private static object? Current(RopeDto rope, RopeProperty property) => property switch
    {
        RopeProperty.Brand => rope.Brand?.BrandId,
        RopeProperty.Category => CategoryCode(rope.Category),
        _ => typeof(RopeDto).GetProperty(property.ToString())!.GetValue(rope)
    };
    private static object? Proposed(RopeEditSuggestionDto change) => change.RopeProperty switch
    {
        RopeProperty.Brand => change.BrandId ?? change.Brand?.BrandId,
        RopeProperty.Category => CategoryCode(change.Category),
        _ => typeof(RopeEditSuggestionDto).GetProperty(change.RopeProperty.ToString())!.GetValue(change)
    };
    private static object? CategoryCode(CategoryDto? category) => category == null ? null :
        JsonSerializer.SerializeToElement(V1Fields.FromInternal(category.Category));
}
