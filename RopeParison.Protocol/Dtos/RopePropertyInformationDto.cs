namespace RopeParison.Protocol
{
    // Measurement metadata is shared; visibility and formatting belong to the client.
    public sealed class RopePropertyInformationDto
    {
        public string LogicalName { get; } = "";
        public string Name { get; } = "";
        public string Unit { get; } = "";
        public RopePropertyInformationType Type { get; }
        public RopePropertyAxisType AxisType { get; }

        public RopePropertyInformationDto(string logicalName, string name, string unit, RopePropertyInformationType type, RopePropertyAxisType axisType)
        {
            LogicalName = logicalName;
            Name = name;
            Unit = unit;
            Type = type;
            AxisType = axisType;
        }

        public RopePropertyInformationDto() { }
    }

    public enum RopePropertyInformationType
    {
        Int,
        Double,
        String

    }

    public enum RopePropertyAxisType
    {
        Other,
        RopeName,
        BrandName,
        CategoryName,
        NumberLessThan50,
        KiloNewton,
        Percentage,
        GramPerMetre,
        Millimetre,
        MillimetreSquared,
        GramPerMillimetreCubed,
    }
}
