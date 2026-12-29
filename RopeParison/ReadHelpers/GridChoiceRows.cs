using RopeParison.Protocol;

namespace RopeParison.ReadHelpers;

// The typed grid requires typed choice rows, including nested property paths.
// Only the selected value is populated; SQL has already validated the field.
public static class GridChoiceRows
{
    public static RopeDto Create(string field, object? value)
    {
        var row = new RopeDto();
        object current = row;
        var parts = field.Split('.');
        for (var index = 0; index < parts.Length; index++)
        {
            var property = current.GetType().GetProperty(parts[index])
                ?? throw new ArgumentException("Unsupported choice field.", nameof(field));
            if (index == parts.Length - 1)
                property.SetValue(current, value);
            else
            {
                var child = property.GetValue(current) ?? Activator.CreateInstance(property.PropertyType)!;
                property.SetValue(current, child);
                current = child;
            }
        }
        return row;
    }
}
