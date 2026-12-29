using RopeParison.Data.Model;
using RopeParison.Protocol;

namespace RopeParison.Data.Services;

internal static class BrandMapping
{
    internal static void UpdateBrand(Brand brand, BrandDto dto)
    {
        brand.BrandId = dto.BrandId;
        brand.Name = dto.Name;
    }

    internal static BrandDto ToDto(Brand brand) => new()
    {
        BrandId = brand.BrandId,
        Name = brand.Name
    };
}
