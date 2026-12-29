using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RopeParison.Data.Model;
using RopeParison.Protocol;

namespace RopeParison.Data.Services;

public partial class RopeDataService
{
    public async Task<int> GetSubmissionRopeIdAsync(int submissionId, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.RopeEditSuggestions.AsNoTracking().Where(s => s.RopeEditSuggestionId == submissionId)
            .Select(s => (int?)s.RopeId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new SubmissionNotFoundException();
    }

    public async Task<RopePageDto> GetModerationPageAsync(RopeTableQuery page, CancellationToken cancellationToken = default)
    {
        page.Validate();
        return await ReadSuggestionsConsistentlyAsync(async db =>
        {
            var query = CreateReadQuery(db).Where(r => r.RopeEditSuggestions.Any());
            var count = await query.CountAsync(cancellationToken);
            var ropes = await RopeTableQueries.Sort(query, page.Sorts).Skip(page.Skip).Take(page.Take).ToListAsync(cancellationToken);
            var ids = ropes.Select(r => r.RopeId).ToArray();
            await AttachSuggestionsAsync(ropes, db.RopeEditSuggestions.Where(s => ids.Contains(s.RopeId)), cancellationToken);
            return new RopePageDto(ropes.Select(ToDto).ToList(), count);
        }, cancellationToken);
    }

    // One serializable transaction keeps parent versions, group membership and the child count consistent.
    // Its shared locks can deadlock with an approval or rejection. The read has written nothing, so rerun it.
    private async Task<T> ReadSuggestionsConsistentlyAsync<T>(Func<DataContext, Task<T>> read, CancellationToken cancellationToken)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
                await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
                var result = await read(db);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch (Exception ex) when (IsDeadlock(ex))
            {
                if (attempt == maximumAttempts) throw new RopeConflictException();
            }
        }
    }

    // EF wraps some transient SQL failures and lets others through unchanged.
    private static bool IsDeadlock(Exception ex) => (ex as SqlException ?? ex.InnerException as SqlException)?.Number == 1205;

    // Count before loading: an oversized backlog is rejected whole, never truncated.
    // Call inside ReadSuggestionsConsistentlyAsync.
    private static async Task AttachSuggestionsAsync(IReadOnlyCollection<Rope> ropes, IQueryable<RopeEditSuggestion> children, CancellationToken cancellationToken)
    {
        children = children.AsNoTracking();
        if (await children.CountAsync(cancellationToken) > RopeReadLimits.MaximumSubmissionChanges) throw RopeReadLimitException.PendingEdits();
        var suggestions = (await children.Include(s => s.Brand).OrderBy(s => s.RopeEditSuggestionId).ToListAsync(cancellationToken))
            .ToLookup(s => s.RopeId);
        foreach (var rope in ropes) rope.RopeEditSuggestions = suggestions[rope.RopeId].ToList();
    }
}
