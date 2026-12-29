using RopeParison.Protocol;

namespace RopeParison.Display;

public sealed record RopeColumn(RopePropertyInformationDto Metadata, bool Visible)
{
    public string NameUnit => Metadata.Label();
    public string? Format => RopeDisplayFormatting.GridFormat(Metadata);
}
