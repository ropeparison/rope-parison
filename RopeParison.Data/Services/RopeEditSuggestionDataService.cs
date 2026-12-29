using RopeParison.Data;
using RopeParison.Data.Model;
using Microsoft.EntityFrameworkCore;
using RopeParison.Protocol;

namespace RopeParison.Data.Services
{

    public interface IRopeEditSuggestionDataService
    {
        RopeEditSuggestionDto ToDto(RopeEditSuggestion ropeEditSuggestion);
    }

    public class RopeEditSuggestionDataService : IRopeEditSuggestionDataService
    {
        public RopeEditSuggestionDto ToDto(RopeEditSuggestion model)
        {
            var dto = new RopeEditSuggestionDto();

            if (model != null)
            {
                dto.RopeEditSuggestionId = model.RopeEditSuggestionId;
                dto.SubmissionId = model.SubmissionId;

                dto.RopeProperty = model.RopeProperty;

                dto.Name = model.Name;
                dto.BrandId = model.BrandId;
                dto.Brand = model.Brand != null ? BrandMapping.ToDto(model.Brand) : null;
                dto.Category = model.Category.ToDto();

                dto.Diameter = model.Diameter;
                dto.MassPerUnitLength = model.MassPerUnitLength;
                dto.SheathPercentage = model.SheathPercentage;

                dto.ImpactForce55kgOneStrand = model.ImpactForce55kgOneStrand;
                dto.ImpactForce80kgOneStrand = model.ImpactForce80kgOneStrand;
                dto.ImpactForce80kgTwoStrand = model.ImpactForce80kgTwoStrand;

                dto.StaticElongation80kgOneStrand = model.StaticElongation80kgOneStrand;
                dto.StaticElongation80kgTwoStrand = model.StaticElongation80kgTwoStrand;

                dto.DynamicElongation55kgOneStrand = model.DynamicElongation55kgOneStrand;
                dto.DynamicElongation80kgOneStrand = model.DynamicElongation80kgOneStrand;
                dto.DynamicElongation80kgTwoStrand = model.DynamicElongation80kgTwoStrand;

                dto.DropsBeforeBreak55kgOneStrand = model.DropsBeforeBreak55kgOneStrand;
                dto.DropsBeforeBreak80kgOneStrand = model.DropsBeforeBreak80kgOneStrand;
                dto.DropsBeforeBreak80kgTwoStrand = model.DropsBeforeBreak80kgTwoStrand;

                dto.SheathSlippage = model.SheathSlippage;

            }

            return dto;
        }

    }

}
