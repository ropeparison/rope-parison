using Microsoft.EntityFrameworkCore;
using RopeParison.Data.Model;
using RopeParison.Protocol;

namespace RopeParison.Data.Services;

public partial class RopeDataService
{
        public async Task AddRopeAsync(RopeDto ropeDto, CancellationToken cancellationToken = default)
        {
            await using (var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var rope = new Rope();

                UpdateRope(rope, ropeDto);
                db.Ropes.Add(rope);

                await SaveChangesAsync(db, cancellationToken);
            }
        }

        public async Task UpdateRopeAsync(RopeDto ropeDto, CancellationToken cancellationToken = default)
        {
            await using (var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var ropes = GetAllRopesQueryable(db);
                var rope = await ropes.SingleOrDefaultAsync(r => r.RopeId == ropeDto.RopeId, cancellationToken)
                    ?? throw new RopeNotFoundException(ropeDto.RopeId);
                CheckVersion(db, rope, ropeDto.RowVersion);

                UpdateRope(rope, ropeDto);
                // Even a no-op update must advance/check the parent version.
                db.Entry(rope).Property(r => r.Name).IsModified = true;
                await SaveChangesAsync(db, cancellationToken);
                ropeDto.RowVersion = rope.RowVersion.ToArray();
            }
        }

        public async Task AddRopeEditSuggestionsAsync(int ropeId, byte[] expectedVersion, IReadOnlyList<RopeEditSuggestionDto> suggestions, CancellationToken cancellationToken = default)
        {
            if (suggestions.Count == 0) return;
            if (suggestions.Select(s => s.RopeProperty).Distinct().Count() != suggestions.Count)
                throw new InvalidOperationException("A submission cannot propose the same field twice.");
            await RunSerializableAsync(async db =>
            {
                // The update lock makes submissions for one rope take turns, so two cannot both claim the last place.
                var rope = await db.Ropes.FromSql($"SELECT * FROM dbo.Ropes WITH (UPDLOCK) WHERE RopeId = {ropeId}").SingleOrDefaultAsync(cancellationToken)
                    ?? throw new RopeNotFoundException(ropeId);
                CheckVersion(db, rope, expectedVersion);
                await CheckPendingSubmissionLimitAsync(db, ropeId, cancellationToken);
                var submissionId = Guid.NewGuid();
                foreach (var dto in suggestions)
                {
                    var suggestion = new RopeEditSuggestion();
                    UpdateRopeEditSuggestion(suggestion, dto);
                    suggestion.RopeEditSuggestionId = 0;
                    suggestion.SubmissionId = submissionId;
                    rope.RopeEditSuggestions.Add(suggestion);
                }
                await SaveChangesAsync(db, cancellationToken);
                return true;
            }, cancellationToken);
        }

        private static async Task CheckPendingSubmissionLimitAsync(DataContext db, int ropeId, CancellationToken cancellationToken)
        {
            var pending = db.RopeEditSuggestions.Where(s => s.RopeId == ropeId);
            // Legacy suggestions have no submission id and each counts as one submission.
            var count = await pending.CountAsync(s => s.SubmissionId == null, cancellationToken)
                + await pending.Where(s => s.SubmissionId != null).Select(s => s.SubmissionId).Distinct().CountAsync(cancellationToken);
            if (count >= RopeWriteLimits.MaximumPendingSubmissionsPerRope) throw new PendingEditLimitException();
        }

        public async Task RemoveRopeAsync(int ropeId, byte[] expectedVersion, CancellationToken cancellationToken = default)
        {
            await using (var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var rope = await db.Ropes.FirstOrDefaultAsync(r => r.RopeId == ropeId, cancellationToken);
                if (rope == null) throw new RopeNotFoundException(ropeId);
                CheckVersion(db, rope, expectedVersion);
                if (rope != null)
                {
                    var rES = await db.RopeEditSuggestions.Where(x => x.RopeId == ropeId).ToListAsync(cancellationToken);
                    db.RopeEditSuggestions.RemoveRange(rES);

                    db.Ropes.Remove(rope);
                    await SaveChangesAsync(db, cancellationToken);
                }
            }
        }

        public async Task VerifyRopeAsync(int ropeId, byte[] expectedVersion, CancellationToken cancellationToken = default)
        {
            await using (var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var rope = await db.Ropes.FirstOrDefaultAsync(r => r.RopeId == ropeId, cancellationToken);
                if (rope == null) throw new RopeNotFoundException(ropeId);
                CheckVersion(db, rope, expectedVersion);
                if (rope != null)
                {
                    rope.Verified = true;
                    db.Entry(rope).Property(r => r.Verified).IsModified = true;
                    await SaveChangesAsync(db, cancellationToken);
                }
            }
        }

        public async Task ImplementRopeEditSuggestionAsync(int ropeEditSuggestionId, int expectedRopeId, byte[] expectedVersion, Func<RopeDto, CancellationToken, Task> prepareForWrite, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(prepareForWrite);
            await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            // Hold read locks until commit: concurrent approvals must not consume
            // the same suggestion or overwrite a rope loaded before another approval.
            await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
            var suggestion = await db.RopeEditSuggestions.SingleOrDefaultAsync(r => r.RopeEditSuggestionId == ropeEditSuggestionId, cancellationToken)
                ?? throw new SubmissionNotFoundException();
            if (suggestion.RopeId != expectedRopeId)
                throw new SubmissionTargetMismatchException();
            var rope = await GetAllRopesQueryable(db).SingleOrDefaultAsync(r => r.RopeId == suggestion.RopeId, cancellationToken)
                ?? throw new RopeNotFoundException(suggestion.RopeId);
            CheckVersion(db, rope, expectedVersion);

            var submission = await GetSubmissionAsync(db, suggestion, cancellationToken);
            foreach (var change in submission) UpdateRope(rope, change);
            // An approved brand edit changes the FK before EF relationship fixup.
            rope.Brand = await db.Brands.SingleAsync(b => b.BrandId == rope.BrandId, cancellationToken);
            var candidate = ToDto(rope);
            await prepareForWrite(candidate, cancellationToken);
            UpdateRope(rope, candidate);
            db.Entry(rope).Property(r => r.Name).IsModified = true;
            db.RopeEditSuggestions.RemoveRange(submission);
            await SaveChangesAsync(db, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task DeleteRopeEditSuggestionAsync(int ropeEditSuggestionId, CancellationToken cancellationToken = default)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
            var suggestion = await db.RopeEditSuggestions.SingleOrDefaultAsync(r => r.RopeEditSuggestionId == ropeEditSuggestionId, cancellationToken)
                ?? throw new SubmissionNotFoundException();
            db.RopeEditSuggestions.RemoveRange(await GetSubmissionAsync(db, suggestion, cancellationToken));
            await SaveChangesAsync(db, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private static async Task<List<RopeEditSuggestion>> GetSubmissionAsync(DataContext db, RopeEditSuggestion suggestion, CancellationToken cancellationToken)
        {
            // Legacy suggestions have no submission id and remain standalone.
            return suggestion.SubmissionId.HasValue
                ? await db.RopeEditSuggestions.Where(s => s.RopeId == suggestion.RopeId && s.SubmissionId == suggestion.SubmissionId)
                    .OrderBy(s => s.RopeEditSuggestionId).ToListAsync(cancellationToken)
                : new List<RopeEditSuggestion> { suggestion };
        }

        public async Task<bool> IsRopeNameUniqueAsync(int ropeId, string name, CancellationToken cancellationToken = default)
        {
            await using (var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
            {
                var normalized = name.Trim();
                bool duplicate = await db.Ropes.Where(r => r.RopeId != ropeId)
                    .AnyAsync(r => EF.Property<string>(r, "NormalizedName") == normalized, cancellationToken);
                var unique = !duplicate;
                return unique;
            }
        }


        private static async Task SaveChangesAsync(DataContext db, CancellationToken cancellationToken)
        {
            try { await db.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateConcurrencyException) { throw new RopeConflictException(); }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
                && (sql.Number == 2601 || sql.Number == 2627)
                && sql.Message.Contains("UX_Ropes_NormalizedName", StringComparison.Ordinal))
            { throw new DuplicateRopeNameException(); }
        }

}
