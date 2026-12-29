using RopeParison.Protocol;
using RopeParison.Logic.Protocol.Extensions;

namespace RopeParison.Logic.Services
{
    public interface ICategoryService
    {
        List<CategoryDto> GetAllCategorys(); //Deliberate incorrect pluralisation

        //Category checks
        bool IsHalf(RopeDto rope);
        bool IsTwin(RopeDto rope);
        bool IsHalfTwinOrTriple(RopeDto rope);
        bool IsHalfTwin(RopeDto rope);
        bool IsTriple(RopeDto rope);

        bool Has_ImpactForce55kgOneStrand(RopeDto rope);
        bool Has_ImpactForce80kgOneStrand(RopeDto rope);
        bool Has_ImpactForce80kgTwoStrand(RopeDto rope);

        bool Has_StaticElongation80kgOneStrand(RopeDto rope);
        bool Has_StaticElongation80kgTwoStrand(RopeDto rope);

        bool Has_DynamicElongation55kgOneStrand(RopeDto rope);
        bool Has_DynamicElongation80kgOneStrand(RopeDto rope);
        bool Has_DynamicElongation80kgTwoStrand(RopeDto rope);

        bool Has_DropsBeforeBreak55kgOneStrand(RopeDto rope);
        bool Has_DropsBeforeBreak80kgOneStrand(RopeDto rope);
        bool Has_DropsBeforeBreak80kgTwoStrand(RopeDto rope);

    }

    public class CategoryService : ICategoryService
    {
        public List<CategoryDto> GetAllCategorys() => Enum.GetValues<Category>().Select(c => c.ToDto()).ToList();
        public bool IsHalf(RopeDto rope) => rope?.Category?.Category == Category.Half;
        public bool IsTwin(RopeDto rope) => rope?.Category?.Category == Category.Twin;
        public bool IsHalfTwin(RopeDto rope) => rope?.Category?.Category == Category.HalfTwin;
        public bool IsTriple(RopeDto rope) => rope?.Category?.Category == Category.Triple;
        public bool IsHalfTwinOrTriple(RopeDto rope) => rope?.Category?.Category is Category.HalfTwin or Category.Triple;
        public bool Has_ImpactForce55kgOneStrand(RopeDto rope) => rope.Has_ImpactForce55kgOneStrand();
        public bool Has_ImpactForce80kgOneStrand(RopeDto rope) => rope.Has_ImpactForce80kgOneStrand();
        public bool Has_ImpactForce80kgTwoStrand(RopeDto rope) => rope.Has_ImpactForce80kgTwoStrand();
        public bool Has_StaticElongation80kgOneStrand(RopeDto rope) => rope.Has_StaticElongation80kgOneStrand();
        public bool Has_StaticElongation80kgTwoStrand(RopeDto rope) => rope.Has_StaticElongation80kgTwoStrand();
        public bool Has_DynamicElongation55kgOneStrand(RopeDto rope) => rope.Has_DynamicElongation55kgOneStrand();
        public bool Has_DynamicElongation80kgOneStrand(RopeDto rope) => rope.Has_DynamicElongation80kgOneStrand();
        public bool Has_DynamicElongation80kgTwoStrand(RopeDto rope) => rope.Has_DynamicElongation80kgTwoStrand();
        public bool Has_DropsBeforeBreak55kgOneStrand(RopeDto rope) => rope.Has_DropsBeforeBreak55kgOneStrand();
        public bool Has_DropsBeforeBreak80kgOneStrand(RopeDto rope) => rope.Has_DropsBeforeBreak80kgOneStrand();
        public bool Has_DropsBeforeBreak80kgTwoStrand(RopeDto rope) => rope.Has_DropsBeforeBreak80kgTwoStrand();
    }
}
