using RopeParison.Protocol.Persistence;
using RopeParison.Data;
using RopeParison.Data.Model;
using Microsoft.EntityFrameworkCore;
using RopeParison.Protocol;

namespace RopeParison.Data.Services
{

    public class BrandDataService : IBrandDataService
    {
        private IDbContextFactory<DataContext> _dbContextFactory;

        public BrandDataService(IDbContextFactory<DataContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        public async Task<List<BrandDto>> GetAllBrandsAsync(CancellationToken cancellationToken = default)
        {
            await using (var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                IQueryable<Brand> brands = db.Brands.AsNoTracking();
                brands = brands.OrderBy(b => b.Name).ThenBy(b => b.BrandId); //Default order alphabetically.

                var brandList = await brands.Take(RopeReadLimits.MaximumChoiceRows + 1).ToListAsync(cancellationToken);
                
                if (brandList.Count > RopeReadLimits.MaximumChoiceRows) throw new RopeReadLimitException();
                return brandList.Select(x => BrandMapping.ToDto(x)).ToList();
            }
        }

        public async Task<BrandDto> GetBrandByIdAsync(int brandId, CancellationToken cancellationToken = default)
        {
            await using (var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var brand = await db.Brands.AsNoTracking().FirstOrDefaultAsync(r => r.BrandId == brandId, cancellationToken);
                if (brand == null)
                {
                    brand = new Brand();
                    brand.BrandId = 0;
                }
                return BrandMapping.ToDto(brand);
            }
        }

        public async Task<BrandDto> GetBrandByNameAsync(string brandName, CancellationToken cancellationToken = default)
        {
            await using (var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var brand = await db.Brands.AsNoTracking().FirstOrDefaultAsync(r => r.Name == brandName, cancellationToken);
                if (brand == null)
                {
                    brand = new Brand();
                    brand.BrandId = 0;
                }
                return BrandMapping.ToDto(brand);
            }
        }


    }
}
