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

        public void AddRope(RopeDto ropeDto)
        {
            using (var db = _dbContextFactory.CreateDbContext())
            {
                var rope = new Rope();

                UpdateRope(rope, ropeDto);
                db.Ropes.Add(rope);

                SaveChanges(db);
            }
        }

        public void UpdateRope(RopeDto ropeDto)
        {
            using (var db = _dbContextFactory.CreateDbContext())
            {
                var ropes = GetAllRopesQueryable(db);
                var rope = ropes.SingleOrDefault(r => r.RopeId == ropeDto.RopeId)
                    ?? throw new RopeNotFoundException(ropeDto.RopeId);
                CheckVersion(db, rope, ropeDto.RowVersion);

                UpdateRope(rope, ropeDto);
                // Even a no-op update must advance/check the parent version.
                db.Entry(rope).Property(r => r.Name).IsModified = true;
                SaveChanges(db);
                ropeDto.RowVersion = rope.RowVersion.ToArray();
            }
        }

        public void AddRopeEditSuggestions(int ropeId, byte[] expectedVersion, IReadOnlyList<RopeEditSuggestionDto> suggestions)
        {
            if (suggestions.Count == 0) return;
            if (suggestions.Select(s => s.RopeProperty).Distinct().Count() != suggestions.Count)
                throw new InvalidOperationException("A submission cannot propose the same field twice.");
            using var db = _dbContextFactory.CreateDbContext();
            using var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
            var rope = db.Ropes.SingleOrDefault(r => r.RopeId == ropeId)
                ?? throw new RopeNotFoundException(ropeId);
            CheckVersion(db, rope, expectedVersion);
            var submissionId = Guid.NewGuid();
            foreach (var dto in suggestions)
            {
                var suggestion = new RopeEditSuggestion();
                UpdateRopeEditSuggestion(suggestion, dto);
                suggestion.RopeEditSuggestionId = 0;
                suggestion.SubmissionId = submissionId;
                rope.RopeEditSuggestions.Add(suggestion);
            }
            SaveChanges(db);
            transaction.Commit();
        }

        public void RemoveRope(int ropeId, byte[] expectedVersion)
        {
            using (var db = _dbContextFactory.CreateDbContext())
            {
                var rope = db.Ropes.FirstOrDefault(r => r.RopeId == ropeId);
                if (rope == null) throw new RopeNotFoundException(ropeId);
                CheckVersion(db, rope, expectedVersion);
                if (rope != null)
                {
                    var rES = db.RopeEditSuggestions.Where(x => x.RopeId == ropeId);
                    db.RopeEditSuggestions.RemoveRange(rES);

                    db.Ropes.Remove(rope);
                    SaveChanges(db);
                }
            }
        }

        public void VerifyRope(int ropeId, byte[] expectedVersion)
        {
            using (var db = _dbContextFactory.CreateDbContext())
            {
                var rope = db.Ropes.FirstOrDefault(r => r.RopeId == ropeId);
                if (rope == null) throw new RopeNotFoundException(ropeId);
                CheckVersion(db, rope, expectedVersion);
                if (rope != null)
                {
                    rope.Verified = true;
                    db.Entry(rope).Property(r => r.Verified).IsModified = true;
                    SaveChanges(db);
                }
            }
        }

        public void ImplementRopeEditSuggestion(int ropeEditSuggestionId, int expectedRopeId, byte[] expectedVersion, Action<RopeDto> prepareForWrite)
        {
            ArgumentNullException.ThrowIfNull(prepareForWrite);
            using var db = _dbContextFactory.CreateDbContext();
            // Hold read locks until commit: concurrent approvals must not consume
            // the same suggestion or overwrite a rope loaded before another approval.
            using var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
            var suggestion = db.RopeEditSuggestions.SingleOrDefault(r => r.RopeEditSuggestionId == ropeEditSuggestionId)
                ?? throw new SubmissionNotFoundException();
            if (suggestion.RopeId != expectedRopeId)
                throw new SubmissionTargetMismatchException();
            var rope = GetAllRopesQueryable(db).SingleOrDefault(r => r.RopeId == suggestion.RopeId)
                ?? throw new RopeNotFoundException(suggestion.RopeId);
            CheckVersion(db, rope, expectedVersion);

            var submission = GetSubmission(db, suggestion);
            foreach (var change in submission) UpdateRope(rope, change);
            // An approved brand edit changes the FK before EF relationship fixup.
            rope.Brand = db.Brands.Single(b => b.BrandId == rope.BrandId);
            var candidate = ToDto(rope);
            prepareForWrite(candidate);
            UpdateRope(rope, candidate);
            db.Entry(rope).Property(r => r.Name).IsModified = true;
            db.RopeEditSuggestions.RemoveRange(submission);
            SaveChanges(db);
            transaction.Commit();
        }

        public void DeleteRopeEditSuggestion(int ropeEditSuggestionId)
        {
            using var db = _dbContextFactory.CreateDbContext();
            using var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
            var suggestion = db.RopeEditSuggestions.SingleOrDefault(r => r.RopeEditSuggestionId == ropeEditSuggestionId)
                ?? throw new SubmissionNotFoundException();
            db.RopeEditSuggestions.RemoveRange(GetSubmission(db, suggestion));
            SaveChanges(db);
            transaction.Commit();
        }

        private static List<RopeEditSuggestion> GetSubmission(DataContext db, RopeEditSuggestion suggestion)
        {
            // Legacy suggestions have no submission id and remain standalone.
            return suggestion.SubmissionId.HasValue
                ? db.RopeEditSuggestions.Where(s => s.RopeId == suggestion.RopeId && s.SubmissionId == suggestion.SubmissionId)
                    .OrderBy(s => s.RopeEditSuggestionId).ToList()
                : new List<RopeEditSuggestion> { suggestion };
        }

        public bool IsRopeNameUnique(int ropeId, string name)
        {
            using (var db = _dbContextFactory.CreateDbContext())
            {
                var normalized = name.Trim();
                bool duplicate = db.Ropes.Where(r => r.RopeId != ropeId)
                    .Any(r => EF.Property<string>(r, "NormalizedName") == normalized);
                var unique = !duplicate;
                return unique;
            }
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

        private static void SaveChanges(DataContext db)
        {
            try { db.SaveChanges(); }
            catch (DbUpdateConcurrencyException) { throw new RopeConflictException(); }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
                && (sql.Number == 2601 || sql.Number == 2627)
                && sql.Message.Contains("UX_Ropes_NormalizedName", StringComparison.Ordinal))
            { throw new DuplicateRopeNameException(); }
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
