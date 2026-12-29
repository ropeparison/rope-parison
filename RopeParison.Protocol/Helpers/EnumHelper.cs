
namespace RopeParison.Helpers
{
    public static class EnumHelper
    {
        public static T GetAttributeOfType<T>(this Enum enumVal) where T : System.Attribute
        {
            return enumVal.GetType().GetMember(enumVal.ToString()).FirstOrDefault()?
                .GetCustomAttributes(typeof(T), false).OfType<T>().FirstOrDefault()
                ?? throw new ArgumentException($"Missing {typeof(T).Name} for {enumVal}.", nameof(enumVal));
        }
    }
}
