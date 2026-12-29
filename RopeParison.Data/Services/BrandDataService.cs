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

        public void AddBrand(BrandDto brandDto)
        {
            using(var db = _dbContextFactory.CreateDbContext())
            {
                var brand = new Brand();
                BrandMapping.UpdateBrand(brand, brandDto);

                db.Brands.Add(brand);
                db.SaveChanges();
            }
        }

        public void UpdateBrand(BrandDto brandDto)
        {
            using (var db = _dbContextFactory.CreateDbContext())
            {
                var brand = db.Brands.First(r => r.BrandId == brandDto.BrandId);

                BrandMapping.UpdateBrand(brand, brandDto);

                db.SaveChanges();
            }
        }

        public void RemoveBrand(int brandId)
        {
            using(var db =_dbContextFactory.CreateDbContext())
            {
                var brand = db.Brands.FirstOrDefault(r => r.BrandId == brandId);
                if (brand != null)
                {
                    db.Brands.Remove(brand);
                    db.SaveChanges();
                }
            }
        }



        

        public bool IsBrandNameUnique(string name)
        {
            using (var db = _dbContextFactory.CreateDbContext())
            {
                bool test = db.Brands.Any(r => r.Name == name);
                return !test;
            }
        }


    }
}
