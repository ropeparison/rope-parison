using RopeParison.Protocol.Persistence;
using RopeParison.Protocol;

namespace RopeParison.Logic.Services
{

    public interface IBrandService
    {
        Task<List<BrandDto>> GetAllBrandsAsync(CancellationToken cancellationToken = default);
        Task<BrandDto> GetBrandByIdAsync(int brandId, CancellationToken cancellationToken = default);
        Task<BrandDto> GetBrandByNameAsync(string brandName, CancellationToken cancellationToken = default);
    }

    public class BrandService : IBrandService
    {
        private readonly IBrandDataService _brandDataService;

        public BrandService(IBrandDataService brandDataService)
        {
            _brandDataService = brandDataService;
        }
        //-------------------------------------------------------------------------

        public Task<List<BrandDto>> GetAllBrandsAsync(CancellationToken cancellationToken = default) => _brandDataService.GetAllBrandsAsync(cancellationToken);

        public Task<BrandDto> GetBrandByIdAsync(int brandId, CancellationToken cancellationToken = default) => _brandDataService.GetBrandByIdAsync(brandId, cancellationToken);

        public Task<BrandDto> GetBrandByNameAsync(string brandName, CancellationToken cancellationToken = default) => _brandDataService.GetBrandByNameAsync(brandName, cancellationToken);

    }
}
