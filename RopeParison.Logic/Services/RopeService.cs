using RopeParison.Logic.Calculations;
using RopeParison.Protocol.Persistence;
using RopeParison.Protocol;
using System.Reflection;
using FluentValidation;
using RopeParison.Logic.Protocol.Validators;

namespace RopeParison.Logic.Services
{

    public interface IRopeService
    {
        //Gets
        Task<List<RopeDto>> GetRopes_AllAsync(CancellationToken cancellationToken = default);
        Task<List<RopeDto>> GetRopes_All_IncEditSuggestionsAsync(CancellationToken cancellationToken = default);
        Task<List<RopeDto>> GetRopes_VerifiedAsync(bool verified, CancellationToken cancellationToken = default);
        Task<List<RopeDto>> GetRopes_WithEditSuggestionsAsync(CancellationToken cancellationToken = default);
        Task<List<RopeDto>> GetRopes_FilteredAAsync(RopeFilterADto filter, CancellationToken cancellationToken = default);
        Task<List<RopeDto>> GetRopes_FilteredBAsync(RopeFilterDto filter, CancellationToken cancellationToken = default);
        Task<RopeDto> GetRopeByIdAsync(int ropeId, CancellationToken cancellationToken = default);
        Task<RopeDto> GetRopeById_IncEditSuggestionsAsync(int ropeId, CancellationToken cancellationToken = default);

        Task<RopePageDto> GetRopesPageAsync(RopeFilterADto filter, RopeTableQuery page, CancellationToken cancellationToken = default);
        Task<RopePageDto> GetRopesPageAsync(RopeFilterDto filter, RopeTableQuery page, CancellationToken cancellationToken = default);
        Task<List<object?>> GetRopeColumnValuesAsync(RopeFilterADto filter, RopeTableQuery page, string field, CancellationToken cancellationToken = default);
        Task<List<RopeOptionDto>> GetRopeOptionsAsync(RopeLookupMode mode, CancellationToken cancellationToken = default);

        Task<RopePageDto> GetModerationPageAsync(RopeTableQuery page, string? password, CancellationToken cancellationToken = default);
        Task ApproveSubmissionAsync(int submissionId, byte[] expectedVersion, string? password, CancellationToken cancellationToken = default);

        Task AddRopeAsync(RopeDto rope, CancellationToken cancellationToken = default);
        Task<bool> SubmitRopeEditSuggestionAsync(RopeDto rope, RopeDto proposal, CancellationToken cancellationToken = default);
        Task ApproveRopeEditSuggestionAsync(int suggestionId, int ropeId, byte[] expectedVersion, string? password, CancellationToken cancellationToken = default);
        Task DeleteRopeEditSuggestionAsync(int suggestionId, string? password, CancellationToken cancellationToken = default);
        Task UpdateRopeAsync(RopeDto rope, string? password, CancellationToken cancellationToken = default);
        Task RemoveRopeAsync(int ropeId, byte[] expectedVersion, string? password, CancellationToken cancellationToken = default);
        Task VerifyRopeAsync(int ropeId, byte[] expectedVersion, string? password, CancellationToken cancellationToken = default);
        Task<bool> IsRopeNameUniqueAsync(int ropeId, string name, CancellationToken cancellationToken = default);

        //Updates
        void AddRope(RopeDto rope);
        bool SubmitRopeEditSuggestion(RopeDto rope, RopeDto ropeEdit);
        void ApproveRopeEditSuggestion(int ropeEditSuggestionId, int ropeId, byte[] expectedVersion, string? password);
        void DeleteRopeEditSuggestion(int ropeEditSuggestionId, string? password);
        void UpdateRope(RopeDto rope, string? password);
        void RemoveRope(int ropeId, byte[] expectedVersion, string? password);
        void VerifyRope(int ropeId, byte[] expectedVersion, string? password);

        //Other
        bool IsRopeNameUnique(int ropeId, string name);

        
    }

    public partial class RopeService : IRopeService
    {
        private readonly IRopeDataService _ropeDataService;
        private readonly ICategoryService _categoryService;
        private readonly IPasswordService _passwordService;

        public RopeService(IRopeDataService ropeDataService, ICategoryService categoryService, IPasswordService passwordService)
        {
            _ropeDataService = ropeDataService;
            _categoryService = categoryService;
            _passwordService = passwordService ?? throw new ArgumentNullException(nameof(passwordService));
        }
        //-------------------------------------------------------------------------

        //#############################################################
        //GetRopes

        public Task<List<RopeDto>> GetRopes_AllAsync(CancellationToken cancellationToken = default) => _ropeDataService.GetRopes_AllAsync(cancellationToken);

        public Task<List<RopeDto>> GetRopes_All_IncEditSuggestionsAsync(CancellationToken cancellationToken = default) => _ropeDataService.GetRopes_All_IncEditSuggestionsAsync(cancellationToken);

        public Task<List<RopeDto>> GetRopes_VerifiedAsync(bool verified, CancellationToken cancellationToken = default) => _ropeDataService.GetRopes_VerifiedAsync(verified, cancellationToken);

        public Task<List<RopeDto>> GetRopes_WithEditSuggestionsAsync(CancellationToken cancellationToken = default) => _ropeDataService.GetRopes_WithEditSuggestionsAsync(cancellationToken);

        public Task<List<RopeDto>> GetRopes_FilteredAAsync(RopeFilterADto filter, CancellationToken cancellationToken = default) => _ropeDataService.GetRopes_FilteredAAsync(filter, cancellationToken);

        public Task<List<RopeDto>> GetRopes_FilteredBAsync(RopeFilterDto filter, CancellationToken cancellationToken = default) => _ropeDataService.GetRopes_FilteredBAsync(filter, cancellationToken);

        public Task<RopeDto> GetRopeByIdAsync(int ropeId, CancellationToken cancellationToken = default) => _ropeDataService.GetRopeByIdAsync(ropeId, cancellationToken);

        public Task<RopeDto> GetRopeById_IncEditSuggestionsAsync(int ropeId, CancellationToken cancellationToken = default) => _ropeDataService.GetRopeById_IncEditSuggestionsAsync(ropeId, cancellationToken);

        public Task<RopePageDto> GetRopesPageAsync(RopeFilterADto filter, RopeTableQuery page, CancellationToken cancellationToken = default) => _ropeDataService.GetRopesPageAsync(filter, page, cancellationToken);

        public Task<RopePageDto> GetRopesPageAsync(RopeFilterDto filter, RopeTableQuery page, CancellationToken cancellationToken = default) => _ropeDataService.GetRopesPageAsync(filter, page, cancellationToken);

        public Task<List<object?>> GetRopeColumnValuesAsync(RopeFilterADto filter, RopeTableQuery page, string field, CancellationToken cancellationToken = default) => _ropeDataService.GetRopeColumnValuesAsync(filter, page, field, cancellationToken);

        public Task<List<RopeOptionDto>> GetRopeOptionsAsync(RopeLookupMode mode, CancellationToken cancellationToken = default) => _ropeDataService.GetRopeOptionsAsync(mode, cancellationToken);

        public Task<RopePageDto> GetModerationPageAsync(RopeTableQuery page, string? password, CancellationToken cancellationToken = default)
        {
            RequirePassword(password, _passwordService.CheckPassword_Edit);
            return _ropeDataService.GetModerationPageAsync(page, cancellationToken);
        }

        public async Task ApproveSubmissionAsync(int submissionId, byte[] expectedVersion, string? password, CancellationToken cancellationToken = default)
        {
            RequirePassword(password, _passwordService.CheckPassword_Edit);
            var ropeId = await _ropeDataService.GetSubmissionRopeIdAsync(submissionId, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            await _ropeDataService.ImplementRopeEditSuggestionAsync(submissionId, ropeId, expectedVersion, PrepareForWriteAsync, cancellationToken);
        }

        public void AddRope(RopeDto ropeDto)
        {
            PrepareForWrite(ropeDto);
            ropeDto.Verified = false;

            _ropeDataService.AddRope(ropeDto);
        }

        public bool SubmitRopeEditSuggestion(RopeDto rope, RopeDto ropeEdit)
        {
            ArgumentNullException.ThrowIfNull(rope);
            ArgumentNullException.ThrowIfNull(ropeEdit);
            if (rope.RopeId <= 0 || rope.RopeId != ropeEdit.RopeId)
                throw new InvalidOperationException("The edit must refer to the selected rope.");
            PrepareForWrite(ropeEdit);
            var changes = BuildEditChanges(rope, ropeEdit);
            if (changes.Count == 0) return false;
            _ropeDataService.AddRopeEditSuggestions(rope.RopeId, rope.RowVersion, changes);
            return true;
        }

        private static List<RopeEditSuggestionDto> BuildEditChanges(RopeDto rope, RopeDto ropeEdit)
        {
            RopeEditSuggestionDto rES = new RopeEditSuggestionDto();

            var changes = new List<RopeEditSuggestionDto>();
            if (rope.Name != ropeEdit.Name) { rES.Name = ropeEdit.Name; rES.RopeProperty = RopeProperty.Name; changes.Add(rES); rES = new RopeEditSuggestionDto(); }
            ArgumentNullException.ThrowIfNull(rope.Brand);
            ArgumentNullException.ThrowIfNull(ropeEdit.Brand);
            if (rope.Brand.BrandId != ropeEdit.Brand.BrandId) { rES.BrandId = ropeEdit.Brand.BrandId; rES.RopeProperty = RopeProperty.Brand; changes.Add(rES); rES = new RopeEditSuggestionDto(); }
            if (rope.Category?.Category != ropeEdit.Category?.Category) { rES.Category = ropeEdit.Category; rES.RopeProperty = RopeProperty.Category; changes.Add(rES); rES = new RopeEditSuggestionDto(); }

            if (rope.Diameter != ropeEdit.Diameter) { rES.Diameter = ropeEdit.Diameter; rES.RopeProperty = RopeProperty.Diameter; changes.Add(rES); rES = new RopeEditSuggestionDto(); }
            if (rope.MassPerUnitLength != ropeEdit.MassPerUnitLength) { rES.MassPerUnitLength = ropeEdit.MassPerUnitLength; rES.RopeProperty = RopeProperty.MassPerUnitLength; changes.Add(rES); rES = new RopeEditSuggestionDto(); }
            if (rope.SheathPercentage != ropeEdit.SheathPercentage) { rES.SheathPercentage = ropeEdit.SheathPercentage; rES.RopeProperty = RopeProperty.SheathPercentage; changes.Add(rES); rES = new RopeEditSuggestionDto(); }

            if (rope.ImpactForce55kgOneStrand != ropeEdit.ImpactForce55kgOneStrand) { rES.ImpactForce55kgOneStrand = ropeEdit.ImpactForce55kgOneStrand; rES.RopeProperty = RopeProperty.ImpactForce55kgOneStrand; changes.Add(rES); rES = new RopeEditSuggestionDto(); }
            if (rope.ImpactForce80kgOneStrand != ropeEdit.ImpactForce80kgOneStrand) { rES.ImpactForce80kgOneStrand = ropeEdit.ImpactForce80kgOneStrand; rES.RopeProperty = RopeProperty.ImpactForce80kgOneStrand; changes.Add(rES); rES = new RopeEditSuggestionDto(); }
            if (rope.ImpactForce80kgTwoStrand != ropeEdit.ImpactForce80kgTwoStrand) { rES.ImpactForce80kgTwoStrand = ropeEdit.ImpactForce80kgTwoStrand; rES.RopeProperty = RopeProperty.ImpactForce80kgTwoStrand; changes.Add(rES); rES = new RopeEditSuggestionDto(); }

            if (rope.StaticElongation80kgOneStrand != ropeEdit.StaticElongation80kgOneStrand) { rES.StaticElongation80kgOneStrand = ropeEdit.StaticElongation80kgOneStrand; rES.RopeProperty = RopeProperty.StaticElongation80kgOneStrand; changes.Add(rES); rES = new RopeEditSuggestionDto(); }
            if (rope.StaticElongation80kgTwoStrand != ropeEdit.StaticElongation80kgTwoStrand) { rES.StaticElongation80kgTwoStrand = ropeEdit.StaticElongation80kgTwoStrand; rES.RopeProperty = RopeProperty.StaticElongation80kgTwoStrand; changes.Add(rES); rES = new RopeEditSuggestionDto(); }

            if (rope.DynamicElongation55kgOneStrand != ropeEdit.DynamicElongation55kgOneStrand) { rES.DynamicElongation55kgOneStrand = ropeEdit.DynamicElongation55kgOneStrand; rES.RopeProperty = RopeProperty.DynamicElongation55kgOneStrand; changes.Add(rES); rES = new RopeEditSuggestionDto(); }
            if (rope.DynamicElongation80kgOneStrand != ropeEdit.DynamicElongation80kgOneStrand) { rES.DynamicElongation80kgOneStrand = ropeEdit.DynamicElongation80kgOneStrand; rES.RopeProperty = RopeProperty.DynamicElongation80kgOneStrand; changes.Add(rES); rES = new RopeEditSuggestionDto(); }
            if (rope.DynamicElongation80kgTwoStrand != ropeEdit.DynamicElongation80kgTwoStrand) { rES.DynamicElongation80kgTwoStrand = ropeEdit.DynamicElongation80kgTwoStrand; rES.RopeProperty = RopeProperty.DynamicElongation80kgTwoStrand; changes.Add(rES); rES = new RopeEditSuggestionDto(); }

            if (rope.DropsBeforeBreak55kgOneStrand != ropeEdit.DropsBeforeBreak55kgOneStrand) { rES.DropsBeforeBreak55kgOneStrand = ropeEdit.DropsBeforeBreak55kgOneStrand; rES.RopeProperty = RopeProperty.DropsBeforeBreak55kgOneStrand; changes.Add(rES); rES = new RopeEditSuggestionDto(); }
            if (rope.DropsBeforeBreak80kgOneStrand != ropeEdit.DropsBeforeBreak80kgOneStrand) { rES.DropsBeforeBreak80kgOneStrand = ropeEdit.DropsBeforeBreak80kgOneStrand; rES.RopeProperty = RopeProperty.DropsBeforeBreak80kgOneStrand; changes.Add(rES); rES = new RopeEditSuggestionDto(); }
            if (rope.DropsBeforeBreak80kgTwoStrand != ropeEdit.DropsBeforeBreak80kgTwoStrand) { rES.DropsBeforeBreak80kgTwoStrand = ropeEdit.DropsBeforeBreak80kgTwoStrand; rES.RopeProperty = RopeProperty.DropsBeforeBreak80kgTwoStrand; changes.Add(rES); rES = new RopeEditSuggestionDto(); }

            if (rope.SheathSlippage != ropeEdit.SheathSlippage) { rES.SheathSlippage = ropeEdit.SheathSlippage; rES.RopeProperty = RopeProperty.SheathSlippage; changes.Add(rES); rES = new RopeEditSuggestionDto(); }

            return changes;
        }

        public void ApproveRopeEditSuggestion(int ropeEditSuggestionId, int ropeId, byte[] expectedVersion, string? password)
        {
            RequirePassword(password, _passwordService.CheckPassword_Edit);
            _ropeDataService.ImplementRopeEditSuggestion(ropeEditSuggestionId, ropeId, expectedVersion, PrepareForWrite);
        }

        public void DeleteRopeEditSuggestion(int ropeEditSuggestionId, string? password)
        {
            RequirePassword(password, _passwordService.CheckPassword_Edit);
            _ropeDataService.DeleteRopeEditSuggestion(ropeEditSuggestionId);
        }

        public void UpdateRope(RopeDto ropeDto, string? password)
        {
            RequirePassword(password, _passwordService.CheckPassword_Edit);
            PrepareForWrite(ropeDto);

            _ropeDataService.UpdateRope(ropeDto);
        }

        public void RemoveRope(int ropeId, byte[] expectedVersion, string? password)
        {
            RequirePassword(password, _passwordService.CheckPassword_Delete);
            _ropeDataService.RemoveRope(ropeId, expectedVersion);
        }

        public void VerifyRope(int ropeId, byte[] expectedVersion, string? password)
        {
            RequirePassword(password, _passwordService.CheckPassword_Verify);
            _ropeDataService.VerifyRope(ropeId, expectedVersion);
        }



        public bool IsRopeNameUnique(int ropeId, string name)
        {
            return _ropeDataService.IsRopeNameUnique(ropeId, name);
        }

        private static void RequirePassword(string? password, Func<string, bool> check)
        {
            if (string.IsNullOrWhiteSpace(password) || !check(password))
                throw new UnauthorizedAccessException("The password does not authorize this operation.");
        }

        private void PrepareForWrite(RopeDto rope)
        {
            ArgumentNullException.ThrowIfNull(rope);
            rope.Name = rope.Name?.Trim();
            new RopeDtoValidator(this).ValidateAndThrow(rope);
            SetRopeValuesNullBasedOnCategory(rope);
            UpdateRopeCalculatedParameterSet(rope);
        }
        
        public void SetRopeValuesNullBasedOnCategory(RopeDto rope)
        {
            if (!_categoryService.Has_ImpactForce55kgOneStrand(rope)) { rope.ImpactForce55kgOneStrand = null; }
            if (!_categoryService.Has_ImpactForce80kgOneStrand(rope)) { rope.ImpactForce80kgOneStrand = null; }
            if (!_categoryService.Has_ImpactForce80kgTwoStrand(rope)) { rope.ImpactForce80kgTwoStrand = null; }

            if (!_categoryService.Has_StaticElongation80kgOneStrand(rope)) { rope.StaticElongation80kgOneStrand = null; }
            if (!_categoryService.Has_StaticElongation80kgTwoStrand(rope)) { rope.StaticElongation80kgTwoStrand = null; }

            if (!_categoryService.Has_DynamicElongation55kgOneStrand(rope)) { rope.DynamicElongation55kgOneStrand = null; }
            if (!_categoryService.Has_DynamicElongation80kgOneStrand(rope)) { rope.DynamicElongation80kgOneStrand = null; }
            if (!_categoryService.Has_DynamicElongation80kgTwoStrand(rope)) { rope.DynamicElongation80kgTwoStrand = null; }

            if (!_categoryService.Has_DropsBeforeBreak55kgOneStrand(rope)) { rope.DropsBeforeBreak55kgOneStrand = null; }
            if (!_categoryService.Has_DropsBeforeBreak80kgOneStrand(rope)) { rope.DropsBeforeBreak80kgOneStrand = null; }
            if (!_categoryService.Has_DropsBeforeBreak80kgTwoStrand(rope)) { rope.DropsBeforeBreak80kgTwoStrand = null; }
        }

        public void UpdateRopeCalculatedParameterSet(RopeDto rope)
        {
            ArgumentNullException.ThrowIfNull(rope);
            var values = RopeCalculator.Calculate(new RopeMeasurements(rope.Diameter, rope.MassPerUnitLength, rope.SheathPercentage));
            // Preserve record identity; replace only the six server-owned values.
            var target = rope.RopeCalculatedParameterSet ??= new RopeCalculatedParameterSetDto { RopeID = rope.RopeId };
            target.Area = values.Area;
            target.SheathArea = values.SheathArea;
            target.CoreArea = values.CoreArea;
            target.CoreDiameter = values.CoreDiameter;
            target.SheathThickness = values.SheathThickness;
            target.Density = values.Density;
        }

    }
}
