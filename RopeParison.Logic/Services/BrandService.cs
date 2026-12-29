using RopeParison.Protocol.Persistence;
using RopeParison.Protocol;

namespace RopeParison.Logic.Services
{

    public interface IBrandService
    {
        Task<List<BrandDto>> GetAllBrandsAsync(CancellationToken cancellationToken = default);
        Task<BrandDto> GetBrandByIdAsync(int brandId, CancellationToken cancellationToken = default);
        Task<BrandDto> GetBrandByNameAsync(string brandName, CancellationToken cancellationToken = default);
        void AddBrand(BrandDto brand);
        void UpdateBrand(BrandDto brand);
        void RemoveBrand(int brandId);
        bool IsBrandNameUnique(string name);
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

        public void AddBrand(BrandDto brandDto)
        {
            //Do calcs
            _brandDataService.AddBrand(brandDto);
        }

        public void UpdateBrand(BrandDto brandDto)
        {
            //Do calcs
            _brandDataService.UpdateBrand(brandDto);
        }

        public void RemoveBrand(int brandId)
        {
            _brandDataService.RemoveBrand(brandId);
        }

        public bool IsBrandNameUnique(string name)
        {
            return _brandDataService.IsBrandNameUnique(name);
        }

    }
}
