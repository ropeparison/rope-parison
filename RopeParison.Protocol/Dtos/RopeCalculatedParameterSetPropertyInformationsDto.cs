namespace RopeParison.Protocol
{
    public class RopeCalculatedParameterSetPropertyInformationsDto
    {
        public RopePropertyInformationDto Area { get; } = new RopePropertyInformationDto("RopeCalculatedParameterSet.Area", "Area", "mm²", RopePropertyInformationType.Double, RopePropertyAxisType.MillimetreSquared);
        public RopePropertyInformationDto SheathArea { get; } = new RopePropertyInformationDto("RopeCalculatedParameterSet.SheathArea", "Sheath Area", "mm\u00b2", RopePropertyInformationType.Double, RopePropertyAxisType.MillimetreSquared); //mm^2
        public RopePropertyInformationDto SheathThickness { get; } = new RopePropertyInformationDto("RopeCalculatedParameterSet.SheathThickness", "Estimated Sheath Thickness", "mm", RopePropertyInformationType.Double, RopePropertyAxisType.Millimetre);
        public RopePropertyInformationDto CoreArea { get; } = new RopePropertyInformationDto("RopeCalculatedParameterSet.CoreArea", "Core Area", "mm²", RopePropertyInformationType.Double, RopePropertyAxisType.MillimetreSquared);
        public RopePropertyInformationDto CoreDiameter { get; } = new RopePropertyInformationDto("RopeCalculatedParameterSet.CoreDiameter", "Core Diameter", "mm", RopePropertyInformationType.Double, RopePropertyAxisType.Millimetre);
        public RopePropertyInformationDto Density { get; } = new RopePropertyInformationDto("RopeCalculatedParameterSet.Density", "Density", "g/mm\u00b3", RopePropertyInformationType.Double, RopePropertyAxisType.GramPerMillimetreCubed); //g/mm^3

    }
}
