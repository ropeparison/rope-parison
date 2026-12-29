using Microsoft.EntityFrameworkCore;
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
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        // Keep parent versions, group membership and child-count preflight consistent.
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        var query = CreateReadQuery(db).Where(r => r.RopeEditSuggestions.Any());
        var count = await query.CountAsync(cancellationToken);
        var ropes = await RopeTableQueries.Sort(query, page.Sorts).Skip(page.Skip).Take(page.Take).ToListAsync(cancellationToken);
        var ids = ropes.Select(r => r.RopeId).ToArray();
        var children = db.RopeEditSuggestions.AsNoTracking().Where(s => ids.Contains(s.RopeId));
        if (await children.CountAsync(cancellationToken) > RopeReadLimits.MaximumSubmissionChanges) throw new RopeReadLimitException();
        var suggestions = await children.Include(s => s.Brand).OrderBy(s => s.RopeEditSuggestionId).ToListAsync(cancellationToken);
        foreach (var rope in ropes) rope.RopeEditSuggestions = suggestions.Where(s => s.RopeId == rope.RopeId).ToList();
        var result = new RopePageDto(ropes.Select(ToDto).ToList(), count);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
