using RopeParison.Protocol;

namespace RopeParison.Logic.Protocol.Extensions;

public static class RopeDtoExtension
{
    public static bool Has_ImpactForce55kgOneStrand(this RopeDto? rope) => CategoryRules.Supports(rope?.Category?.Category, RopeProperty.ImpactForce55kgOneStrand);
    public static bool Has_ImpactForce80kgOneStrand(this RopeDto? rope) => CategoryRules.Supports(rope?.Category?.Category, RopeProperty.ImpactForce80kgOneStrand);
    public static bool Has_ImpactForce80kgTwoStrand(this RopeDto? rope) => CategoryRules.Supports(rope?.Category?.Category, RopeProperty.ImpactForce80kgTwoStrand);
    public static bool Has_StaticElongation80kgOneStrand(this RopeDto? rope) => CategoryRules.Supports(rope?.Category?.Category, RopeProperty.StaticElongation80kgOneStrand);
    public static bool Has_StaticElongation80kgTwoStrand(this RopeDto? rope) => CategoryRules.Supports(rope?.Category?.Category, RopeProperty.StaticElongation80kgTwoStrand);
    public static bool Has_DynamicElongation55kgOneStrand(this RopeDto? rope) => CategoryRules.Supports(rope?.Category?.Category, RopeProperty.DynamicElongation55kgOneStrand);
    public static bool Has_DynamicElongation80kgOneStrand(this RopeDto? rope) => CategoryRules.Supports(rope?.Category?.Category, RopeProperty.DynamicElongation80kgOneStrand);
    public static bool Has_DynamicElongation80kgTwoStrand(this RopeDto? rope) => CategoryRules.Supports(rope?.Category?.Category, RopeProperty.DynamicElongation80kgTwoStrand);
    public static bool Has_DropsBeforeBreak55kgOneStrand(this RopeDto? rope) => CategoryRules.Supports(rope?.Category?.Category, RopeProperty.DropsBeforeBreak55kgOneStrand);
    public static bool Has_DropsBeforeBreak80kgOneStrand(this RopeDto? rope) => CategoryRules.Supports(rope?.Category?.Category, RopeProperty.DropsBeforeBreak80kgOneStrand);
    public static bool Has_DropsBeforeBreak80kgTwoStrand(this RopeDto? rope) => CategoryRules.Supports(rope?.Category?.Category, RopeProperty.DropsBeforeBreak80kgTwoStrand);
}
