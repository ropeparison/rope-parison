namespace RopeParison.Protocol.Persistence;

/// <summary>DTO-based brand persistence operations without entity mapping dependencies.</summary>
public interface IBrandDataService
{
    Task<List<BrandDto>> GetAllBrandsAsync(CancellationToken cancellationToken = default);
    Task<BrandDto> GetBrandByIdAsync(int brandId, CancellationToken cancellationToken = default);
    Task<BrandDto> GetBrandByNameAsync(string brandName, CancellationToken cancellationToken = default);
    void AddBrand(BrandDto brand);
    void UpdateBrand(BrandDto brand);
    void RemoveBrand(int brandId);
    bool IsBrandNameUnique(string name);
}
