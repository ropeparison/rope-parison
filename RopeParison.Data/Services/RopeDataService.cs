using RopeParison.Protocol.Persistence;
using RopeParison.Data;
using RopeParison.Data.Model;
using Microsoft.EntityFrameworkCore;
using RopeParison.Protocol;
using System.Runtime.ConstrainedExecution;

namespace RopeParison.Data.Services
{

    public partial class RopeDataService : IRopeDataService
    {
        private IDbContextFactory<DataContext> _dbContextFactory;
        private IRopeEditSuggestionDataService _ropeEditSuggestionDataService;

        public RopeDataService(IDbContextFactory<DataContext> dbContextFactory,
            IRopeEditSuggestionDataService ropeEditSuggestionDataService)
        {
            _dbContextFactory = dbContextFactory;
            _ropeEditSuggestionDataService = ropeEditSuggestionDataService;
        }


        //-------------------------------
        // Private
        //-------------------------------
        private static void CheckVersion(DataContext db, Rope rope, byte[] expectedVersion)
        {
            if (expectedVersion == null || expectedVersion.Length != 8 || !rope.RowVersion.SequenceEqual(expectedVersion))
                throw new RopeConflictException();
            db.Entry(rope).Property(r => r.RowVersion).OriginalValue = expectedVersion.ToArray();
        }

        private IQueryable<Rope> GetAllRopesQueryable(DataContext db)
        {
            IQueryable<Rope> ropes = db.Ropes.Include(r => r.Brand);
            ropes = ropes.OrderBy(r => r.Name).ThenBy(r => r.RopeId); //Default sort alphabetically.

            return ropes;
        }



        private void UpdateRope(Rope rope, RopeDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto.Brand);
            ArgumentNullException.ThrowIfNull(dto.Category);

            rope.Name = dto.Name;
            UpdateRopeBrand(rope, dto.Brand.BrandId);
            rope.Category = dto.Category.ToModel();

            rope.Diameter = dto.Diameter;
            rope.MassPerUnitLength = dto.MassPerUnitLength;
            rope.SheathPercentage = dto.SheathPercentage;

            rope.ImpactForce55kgOneStrand = dto.ImpactForce55kgOneStrand;
            rope.ImpactForce80kgOneStrand = dto.ImpactForce80kgOneStrand;
            rope.ImpactForce80kgTwoStrand = dto.ImpactForce80kgTwoStrand;

            rope.StaticElongation80kgOneStrand = dto.StaticElongation80kgOneStrand;
            rope.StaticElongation80kgTwoStrand = dto.StaticElongation80kgTwoStrand;

            rope.DynamicElongation55kgOneStrand = dto.DynamicElongation55kgOneStrand;
            rope.DynamicElongation80kgOneStrand = dto.DynamicElongation80kgOneStrand;
            rope.DynamicElongation80kgTwoStrand = dto.DynamicElongation80kgTwoStrand;

            rope.DropsBeforeBreak55kgOneStrand = dto.DropsBeforeBreak55kgOneStrand;
            rope.DropsBeforeBreak80kgOneStrand = dto.DropsBeforeBreak80kgOneStrand;
            rope.DropsBeforeBreak80kgTwoStrand = dto.DropsBeforeBreak80kgTwoStrand;

            rope.SheathSlippage = dto.SheathSlippage;
        }

        private void UpdateRope(Rope rope, RopeEditSuggestion rES)
        {
            if (rES.RopeProperty == RopeProperty.Name) { rope.Name = rES.Name; }
            else if (rES.RopeProperty == RopeProperty.Brand && rES.BrandId.HasValue) { UpdateRopeBrand(rope, rES.BrandId.Value); }
            else if (rES.RopeProperty == RopeProperty.Category && rES.Category.HasValue) { rope.Category = rES.Category.Value; }

            else if (rES.RopeProperty == RopeProperty.Diameter && rES.Diameter.HasValue) { rope.Diameter = rES.Diameter.Value; }
            else if (rES.RopeProperty == RopeProperty.MassPerUnitLength && rES.MassPerUnitLength.HasValue) { rope.MassPerUnitLength = rES.MassPerUnitLength.Value; }
            else if (rES.RopeProperty == RopeProperty.SheathPercentage) { rope.SheathPercentage = rES.SheathPercentage; }

            else if (rES.RopeProperty == RopeProperty.ImpactForce55kgOneStrand) { rope.ImpactForce55kgOneStrand = rES.ImpactForce55kgOneStrand; }
            else if (rES.RopeProperty == RopeProperty.ImpactForce80kgOneStrand) { rope.ImpactForce80kgOneStrand = rES.ImpactForce80kgOneStrand; }
            else if (rES.RopeProperty == RopeProperty.ImpactForce80kgTwoStrand) { rope.ImpactForce80kgTwoStrand = rES.ImpactForce80kgTwoStrand; }

            else if (rES.RopeProperty == RopeProperty.StaticElongation80kgOneStrand) { rope.StaticElongation80kgOneStrand = rES.StaticElongation80kgOneStrand; }
            else if (rES.RopeProperty == RopeProperty.StaticElongation80kgTwoStrand) { rope.StaticElongation80kgTwoStrand = rES.StaticElongation80kgTwoStrand; }

            else if (rES.RopeProperty == RopeProperty.DynamicElongation55kgOneStrand) { rope.DynamicElongation55kgOneStrand = rES.DynamicElongation55kgOneStrand; }
            else if (rES.RopeProperty == RopeProperty.DynamicElongation80kgOneStrand) { rope.DynamicElongation80kgOneStrand = rES.DynamicElongation80kgOneStrand; }
            else if (rES.RopeProperty == RopeProperty.DynamicElongation80kgTwoStrand) { rope.DynamicElongation80kgTwoStrand = rES.DynamicElongation80kgTwoStrand; }

            else if (rES.RopeProperty == RopeProperty.DropsBeforeBreak55kgOneStrand) { rope.DropsBeforeBreak55kgOneStrand = rES.DropsBeforeBreak55kgOneStrand; }
            else if (rES.RopeProperty == RopeProperty.DropsBeforeBreak80kgOneStrand) { rope.DropsBeforeBreak80kgOneStrand = rES.DropsBeforeBreak80kgOneStrand; }
            else if (rES.RopeProperty == RopeProperty.DropsBeforeBreak80kgTwoStrand) { rope.DropsBeforeBreak80kgTwoStrand = rES.DropsBeforeBreak80kgTwoStrand; }

            else if (rES.RopeProperty == RopeProperty.SheathSlippage) { rope.SheathSlippage = rES.SheathSlippage; }

            else
            {
                throw new Exception($"Error applying RopeEditSuggestion: {rES.RopeEditSuggestionId}, RopeProperty: {rES.RopeProperty}.");
            }
        }

        private void UpdateRopeBrand(Rope rope, int brandId)
        {
            // The database FK enforces existence; do not open another context
            // inside a command's transaction just to copy its foreign key.
            rope.BrandId = brandId;
        }

        private void UpdateRopeEditSuggestion(RopeEditSuggestion rES, RopeEditSuggestionDto rESDto)
        {
            rES.RopeEditSuggestionId = rESDto.RopeEditSuggestionId;

            rES.RopeProperty = rESDto.RopeProperty;

            rES.Name = rESDto.Name;
            rES.BrandId = rESDto.BrandId;
            rES.Category = rESDto.Category?.ToModel();

            rES.Diameter = rESDto.Diameter;
            rES.MassPerUnitLength = rESDto.MassPerUnitLength;
            rES.SheathPercentage = rESDto.SheathPercentage;

            rES.ImpactForce55kgOneStrand = rESDto.ImpactForce55kgOneStrand;
            rES.ImpactForce80kgOneStrand = rESDto.ImpactForce80kgOneStrand;
            rES.ImpactForce80kgTwoStrand = rESDto.ImpactForce80kgTwoStrand;

            rES.StaticElongation80kgOneStrand = rESDto.StaticElongation80kgOneStrand;
            rES.StaticElongation80kgTwoStrand = rESDto.StaticElongation80kgTwoStrand;

            rES.DynamicElongation55kgOneStrand = rESDto.DynamicElongation55kgOneStrand;
            rES.DynamicElongation80kgOneStrand = rESDto.DynamicElongation80kgOneStrand;
            rES.DynamicElongation80kgTwoStrand = rESDto.DynamicElongation80kgTwoStrand;

            rES.DropsBeforeBreak55kgOneStrand = rESDto.DropsBeforeBreak55kgOneStrand;
            rES.DropsBeforeBreak80kgOneStrand = rESDto.DropsBeforeBreak80kgOneStrand;
            rES.DropsBeforeBreak80kgTwoStrand = rESDto.DropsBeforeBreak80kgTwoStrand;

            rES.SheathSlippage = rESDto.SheathSlippage;
        }

        private RopeDto ToDto(Rope rope)
        {
            var dto = new RopeDto();

            dto.RopeId = rope.RopeId;
            dto.RowVersion = rope.RowVersion.ToArray();
            dto.Verified = rope.Verified;
            dto.Name = rope.Name;
            dto.Brand = BrandMapping.ToDto(rope.Brand);
            dto.Category = rope.Category.ToDto();

            dto.Diameter = rope.Diameter;
            dto.MassPerUnitLength = rope.MassPerUnitLength;
            dto.SheathPercentage = rope.SheathPercentage;

            dto.ImpactForce55kgOneStrand = rope.ImpactForce55kgOneStrand;
            dto.ImpactForce80kgOneStrand = rope.ImpactForce80kgOneStrand;
            dto.ImpactForce80kgTwoStrand = rope.ImpactForce80kgTwoStrand;

            dto.StaticElongation80kgOneStrand = rope.StaticElongation80kgOneStrand;
            dto.StaticElongation80kgTwoStrand = rope.StaticElongation80kgTwoStrand;

            dto.DynamicElongation55kgOneStrand = rope.DynamicElongation55kgOneStrand;
            dto.DynamicElongation80kgOneStrand = rope.DynamicElongation80kgOneStrand;
            dto.DynamicElongation80kgTwoStrand = rope.DynamicElongation80kgTwoStrand;

            dto.DropsBeforeBreak55kgOneStrand = rope.DropsBeforeBreak55kgOneStrand;
            dto.DropsBeforeBreak80kgOneStrand = rope.DropsBeforeBreak80kgOneStrand;
            dto.DropsBeforeBreak80kgTwoStrand = rope.DropsBeforeBreak80kgTwoStrand;

            dto.SheathSlippage = rope.SheathSlippage;

            dto.RopeCalculatedParameterSet = new RopeCalculatedParameterSetDto
            {
                RopeID = rope.RopeId,
                Area = rope.Area,
                Density = rope.Density,
                CoreArea = rope.CoreArea,
                CoreDiameter = rope.CoreDiameter,
                SheathArea = rope.SheathArea,
                SheathThickness = rope.SheathThickness
            };

            dto.RopeEditSuggestions = rope.RopeEditSuggestions.Any() ? rope.RopeEditSuggestions.Select(x => _ropeEditSuggestionDataService.ToDto(x)).ToList() : new List<RopeEditSuggestionDto>();

            return dto;
        }
    }

}
