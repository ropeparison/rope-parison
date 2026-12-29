namespace RopeParison.Protocol
{
    public class RopePropertyInformationsDto
    {
        public RopePropertyInformationDto RopeId { get; } = new RopePropertyInformationDto("RopeId", "Rope Id", "", RopePropertyInformationType.Int, RopePropertyAxisType.Other);
        public RopePropertyInformationDto Name { get; } = new RopePropertyInformationDto("Name", "Name", "", RopePropertyInformationType.String, RopePropertyAxisType.RopeName);
        public RopePropertyInformationDto Brand { get; } = new RopePropertyInformationDto("Brand.Name", "Brand", "", RopePropertyInformationType.String, RopePropertyAxisType.BrandName);
        public RopePropertyInformationDto Category { get; } = new RopePropertyInformationDto("Category.Name", "Category", "", RopePropertyInformationType.String, RopePropertyAxisType.CategoryName);

        public RopePropertyInformationDto Diameter { get; } = new RopePropertyInformationDto("Diameter", "Diameter", "mm", RopePropertyInformationType.Double, RopePropertyAxisType.Millimetre);
        public RopePropertyInformationDto MassPerUnitLength { get; } = new RopePropertyInformationDto("MassPerUnitLength", "Weight", "g/m", RopePropertyInformationType.Double, RopePropertyAxisType.GramPerMetre);
        public RopePropertyInformationDto SheathPercentage { get; } = new RopePropertyInformationDto("SheathPercentage", "Sheath Percentage", "%", RopePropertyInformationType.Double, RopePropertyAxisType.Percentage);

        public RopePropertyInformationDto ImpactForce55kgOneStrand { get; } = new RopePropertyInformationDto("ImpactForce55kgOneStrand", "Impact Force [55kg, 1 Strand]", "kN", RopePropertyInformationType.Double, RopePropertyAxisType.KiloNewton);
        public RopePropertyInformationDto ImpactForce80kgOneStrand { get; } = new RopePropertyInformationDto("ImpactForce80kgOneStrand", "Impact Force [80kg, 1 Strand]", "kN", RopePropertyInformationType.Double, RopePropertyAxisType.KiloNewton);
        public RopePropertyInformationDto ImpactForce80kgTwoStrand { get; } = new RopePropertyInformationDto("ImpactForce80kgTwoStrand", "Impact Force [80kg, 2 Strand]", "kN", RopePropertyInformationType.Double, RopePropertyAxisType.KiloNewton);

        public RopePropertyInformationDto StaticElongation80kgOneStrand { get; } = new RopePropertyInformationDto("StaticElongation80kgOneStrand", "Static Elongation [80kg, 1 Strand]", "%", RopePropertyInformationType.Double, RopePropertyAxisType.Percentage);
        public RopePropertyInformationDto StaticElongation80kgTwoStrand { get; } = new RopePropertyInformationDto("StaticElongation80kgTwoStrand", "Static Elongation [80kg, 2 Strand]", "%", RopePropertyInformationType.Double, RopePropertyAxisType.Percentage);

        public RopePropertyInformationDto DynamicElongation55kgOneStrand { get; } = new RopePropertyInformationDto("DynamicElongation55kgOneStrand", "Dynamic Elongation [55kg, 1 Strand]", "%", RopePropertyInformationType.Double, RopePropertyAxisType.Percentage);
        public RopePropertyInformationDto DynamicElongation80kgOneStrand { get; } = new RopePropertyInformationDto("DynamicElongation80kgOneStrand", "Dynamic Elongation [80kg, 1 Strand]", "%", RopePropertyInformationType.Double, RopePropertyAxisType.Percentage);
        public RopePropertyInformationDto DynamicElongation80kgTwoStrand { get; } = new RopePropertyInformationDto("DynamicElongation80kgTwoStrand", "Dynamic Elongation [80kg, 2 Strand]", "%", RopePropertyInformationType.Double, RopePropertyAxisType.Percentage);

        public RopePropertyInformationDto DropsBeforeBreak55kgOneStrand { get; } = new RopePropertyInformationDto("DropsBeforeBreak55kgOneStrand", "Drops Before Break [55kg, 1 Strand]", "", RopePropertyInformationType.Int, RopePropertyAxisType.NumberLessThan50);
        public RopePropertyInformationDto DropsBeforeBreak80kgOneStrand { get; } = new RopePropertyInformationDto("DropsBeforeBreak80kgOneStrand", "Drops Before Break [80kg, 1 Strand]", "", RopePropertyInformationType.Int, RopePropertyAxisType.NumberLessThan50);
        public RopePropertyInformationDto DropsBeforeBreak80kgTwoStrand { get; } = new RopePropertyInformationDto("DropsBeforeBreak80kgTwoStrand", "Drops Before Break [80kg, 2 Strand]", "%", RopePropertyInformationType.Int, RopePropertyAxisType.NumberLessThan50);

        public RopePropertyInformationDto SheathSlippage { get; } = new RopePropertyInformationDto("SheathSlippage", "Sheath Slippage", "mm", RopePropertyInformationType.Double, RopePropertyAxisType.Millimetre);

        public RopeCalculatedParameterSetPropertyInformationsDto RoCaPaSePrIn { get; } = new RopeCalculatedParameterSetPropertyInformationsDto();

        public IReadOnlyList<RopePropertyInformationDto> All => Array.AsReadOnly(new[]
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
