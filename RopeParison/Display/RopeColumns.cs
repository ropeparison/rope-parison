using RopeParison.Protocol;

namespace RopeParison.Display;

public sealed class RopeColumns
{
    private static readonly RopePropertyInformationsDto Metadata = new();
    public RopeColumn RopeId { get; }
    public RopeColumn Name { get; }
    public RopeColumn Brand { get; }
    public RopeColumn Category { get; }
    public RopeColumn Diameter { get; }
    public RopeColumn MassPerUnitLength { get; }
    public RopeColumn SheathPercentage { get; }
    public RopeColumn ImpactForce55kgOneStrand { get; }
    public RopeColumn ImpactForce80kgOneStrand { get; }
    public RopeColumn ImpactForce80kgTwoStrand { get; }
    public RopeColumn StaticElongation80kgOneStrand { get; }
    public RopeColumn StaticElongation80kgTwoStrand { get; }
    public RopeColumn DynamicElongation55kgOneStrand { get; }
    public RopeColumn DynamicElongation80kgOneStrand { get; }
    public RopeColumn DynamicElongation80kgTwoStrand { get; }
    public RopeColumn DropsBeforeBreak55kgOneStrand { get; }
    public RopeColumn DropsBeforeBreak80kgOneStrand { get; }
    public RopeColumn DropsBeforeBreak80kgTwoStrand { get; }
    public RopeColumn SheathSlippage { get; }
    public RopeCalculatedColumns RoCaPaSePrIn { get; }
    public IReadOnlyList<RopeColumn> All { get; }
    public int VisibleColCount => All.Count(c => c.Visible);

    public RopeColumns() : this(new ColumnVisibilitySettings()) { }

    public RopeColumns(ColumnVisibilitySettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var applicable = new HashSet<RopeProperty>();
        if (settings.SelectedSingle) applicable.UnionWith(CategoryRules.GetApplicableMeasurements(RopeParison.Protocol.Category.Single));
        if (settings.SelectedHalf) applicable.UnionWith(CategoryRules.GetApplicableMeasurements(RopeParison.Protocol.Category.Half));
        if (settings.SelectedTwin) applicable.UnionWith(CategoryRules.GetApplicableMeasurements(RopeParison.Protocol.Category.Twin));
        RopeId = new(Metadata.RopeId, false);
        Name = new(Metadata.Name, settings.ShowId);
        Brand = new(Metadata.Brand, settings.ShowId);
        Category = new(Metadata.Category, settings.ShowCategory);
        Diameter = new(Metadata.Diameter, settings.ShowBasic);
        MassPerUnitLength = new(Metadata.MassPerUnitLength, settings.ShowBasic);
        SheathPercentage = new(Metadata.SheathPercentage, settings.ShowBasic);
        ImpactForce55kgOneStrand = new(Metadata.ImpactForce55kgOneStrand, settings.ShowImpactForce && applicable.Contains(RopeProperty.ImpactForce55kgOneStrand));
        ImpactForce80kgOneStrand = new(Metadata.ImpactForce80kgOneStrand, settings.ShowImpactForce && applicable.Contains(RopeProperty.ImpactForce80kgOneStrand));
        ImpactForce80kgTwoStrand = new(Metadata.ImpactForce80kgTwoStrand, settings.ShowImpactForce && applicable.Contains(RopeProperty.ImpactForce80kgTwoStrand));
        StaticElongation80kgOneStrand = new(Metadata.StaticElongation80kgOneStrand, settings.ShowStaticElongation && applicable.Contains(RopeProperty.StaticElongation80kgOneStrand));
        StaticElongation80kgTwoStrand = new(Metadata.StaticElongation80kgTwoStrand, settings.ShowStaticElongation && applicable.Contains(RopeProperty.StaticElongation80kgTwoStrand));
        DynamicElongation55kgOneStrand = new(Metadata.DynamicElongation55kgOneStrand, settings.ShowDynamicElongation && applicable.Contains(RopeProperty.DynamicElongation55kgOneStrand));
        DynamicElongation80kgOneStrand = new(Metadata.DynamicElongation80kgOneStrand, settings.ShowDynamicElongation && applicable.Contains(RopeProperty.DynamicElongation80kgOneStrand));
        DynamicElongation80kgTwoStrand = new(Metadata.DynamicElongation80kgTwoStrand, settings.ShowDynamicElongation && applicable.Contains(RopeProperty.DynamicElongation80kgTwoStrand));
        DropsBeforeBreak55kgOneStrand = new(Metadata.DropsBeforeBreak55kgOneStrand, settings.ShowDropsBeforeBreak && applicable.Contains(RopeProperty.DropsBeforeBreak55kgOneStrand));
        DropsBeforeBreak80kgOneStrand = new(Metadata.DropsBeforeBreak80kgOneStrand, settings.ShowDropsBeforeBreak && applicable.Contains(RopeProperty.DropsBeforeBreak80kgOneStrand));
        DropsBeforeBreak80kgTwoStrand = new(Metadata.DropsBeforeBreak80kgTwoStrand, settings.ShowDropsBeforeBreak && applicable.Contains(RopeProperty.DropsBeforeBreak80kgTwoStrand));
        SheathSlippage = new(Metadata.SheathSlippage, false);
        RoCaPaSePrIn = new(Metadata.RoCaPaSePrIn, settings.ShowExtraPhysicalProperties);
        All = Array.AsReadOnly(new[]
        {
            Name,
            Brand,
            Category,
            Diameter,
            MassPerUnitLength,
            SheathPercentage,
            ImpactForce55kgOneStrand,
            ImpactForce80kgOneStrand,
            ImpactForce80kgTwoStrand,
            StaticElongation80kgOneStrand,
            StaticElongation80kgTwoStrand,
            DynamicElongation55kgOneStrand,
            DynamicElongation80kgOneStrand,
            DynamicElongation80kgTwoStrand,
            DropsBeforeBreak55kgOneStrand,
            DropsBeforeBreak80kgOneStrand,
            DropsBeforeBreak80kgTwoStrand,
            SheathSlippage,
            RoCaPaSePrIn.Area,
            RoCaPaSePrIn.SheathArea,
            RoCaPaSePrIn.SheathThickness,
            RoCaPaSePrIn.CoreArea,
            RoCaPaSePrIn.CoreDiameter,
            RoCaPaSePrIn.Density
        });
    }
}

public sealed class RopeCalculatedColumns
{
    public RopeColumn Area { get; }
    public RopeColumn SheathArea { get; }
    public RopeColumn SheathThickness { get; }
    public RopeColumn CoreArea { get; }
    public RopeColumn CoreDiameter { get; }
    public RopeColumn Density { get; }

    internal RopeCalculatedColumns(RopeCalculatedParameterSetPropertyInformationsDto metadata, bool visible)
    {
        Area = new(metadata.Area, visible);
        SheathArea = new(metadata.SheathArea, visible);
        SheathThickness = new(metadata.SheathThickness, visible);
        CoreArea = new(metadata.CoreArea, visible);
        CoreDiameter = new(metadata.CoreDiameter, visible);
        Density = new(metadata.Density, visible);
    }
}
