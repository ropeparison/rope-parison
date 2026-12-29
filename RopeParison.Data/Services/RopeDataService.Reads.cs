using Microsoft.EntityFrameworkCore;
using RopeParison.Data.Model;
using RopeParison.Protocol;

namespace RopeParison.Data.Services;

public partial class RopeDataService
{
    private IQueryable<Rope> CreateReadQuery(DataContext db) => GetAllRopesQueryable(db).AsNoTracking();

    private async Task<List<RopeDto>> ReadCompleteAsync(IQueryable<Rope> query, CancellationToken cancellationToken) =>
        (await ReadCompleteRowsAsync(query, cancellationToken)).Select(ToDto).ToList();

    private static async Task<List<Rope>> ReadCompleteRowsAsync(IQueryable<Rope> query, CancellationToken cancellationToken)
    {
        var rows = await query.Take(RopeReadLimits.MaximumSeriesRows + 1).ToListAsync(cancellationToken);
        if (rows.Count > RopeReadLimits.MaximumSeriesRows) throw new RopeReadLimitException();
        return rows;
    }

    // Both suggestion-inclusive lists contain every rope that has a pending edit,
    // so their child set is the whole suggestion table.
    private Task<List<RopeDto>> ReadCompleteWithSuggestionsAsync(Func<IQueryable<Rope>, IQueryable<Rope>> select, CancellationToken cancellationToken) =>
        ReadSuggestionsConsistentlyAsync(async db =>
        {
            var ropes = await ReadCompleteRowsAsync(select(CreateReadQuery(db)), cancellationToken);
            await AttachSuggestionsAsync(ropes, db.RopeEditSuggestions, cancellationToken);
            return ropes.Select(ToDto).ToList();
        }, cancellationToken);

    public async Task<List<RopeDto>> GetRopes_AllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await ReadCompleteAsync(CreateReadQuery(db), cancellationToken);
    }

    public Task<List<RopeDto>> GetRopes_All_IncEditSuggestionsAsync(CancellationToken cancellationToken = default) =>
        ReadCompleteWithSuggestionsAsync(ropes => ropes, cancellationToken);

    public async Task<List<RopeDto>> GetRopes_VerifiedAsync(bool verified, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await ReadCompleteAsync(CreateReadQuery(db).Where(r => r.Verified == verified), cancellationToken);
    }

    public Task<List<RopeDto>> GetRopes_WithEditSuggestionsAsync(CancellationToken cancellationToken = default) =>
        ReadCompleteWithSuggestionsAsync(ropes => ropes.Where(r => r.RopeEditSuggestions.Any()), cancellationToken);

    public async Task<RopeDto> GetRopeByIdAsync(int ropeId, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return ToDto(await CreateReadQuery(db).FirstOrDefaultAsync(r => r.RopeId == ropeId, cancellationToken)
            ?? throw new RopeNotFoundException(ropeId));
    }

    public Task<RopeDto> GetRopeById_IncEditSuggestionsAsync(int ropeId, CancellationToken cancellationToken = default) =>
        ReadSuggestionsConsistentlyAsync(async db =>
        {
            var rope = await CreateReadQuery(db).FirstOrDefaultAsync(r => r.RopeId == ropeId, cancellationToken)
                ?? throw new RopeNotFoundException(ropeId);
            await AttachSuggestionsAsync(new[] { rope }, db.RopeEditSuggestions.Where(s => s.RopeId == ropeId), cancellationToken);
            return ToDto(rope);
        }, cancellationToken);

    public async Task<List<RopeDto>> GetRopes_FilteredAAsync(RopeFilterADto filter, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await ReadCompleteAsync(FilterA(db, filter), cancellationToken);
    }

    public async Task<List<RopeDto>> GetRopes_FilteredBAsync(RopeFilterDto filter, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await ReadCompleteAsync(FilterB(db, filter), cancellationToken);
    }

    public async Task<RopePageDto> GetRopesPageAsync(RopeFilterADto filter, RopeTableQuery page, CancellationToken cancellationToken = default)
    {
        page.Validate();
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await ReadPageAsync(FilterA(db, filter), page, cancellationToken);
    }

    public async Task<RopePageDto> GetRopesPageAsync(RopeFilterDto filter, RopeTableQuery page, CancellationToken cancellationToken = default)
    {
        page.Validate();
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await ReadPageAsync(FilterB(db, filter), page, cancellationToken);
    }

    private async Task<RopePageDto> ReadPageAsync(IQueryable<Rope> query, RopeTableQuery page, CancellationToken cancellationToken)
    {
        query = RopeTableQueries.Filter(query, page.Filters);
        var count = await query.CountAsync(cancellationToken);
        var rows = await RopeTableQueries.Sort(query, page.Sorts).Skip(page.Skip).Take(page.Take).ToListAsync(cancellationToken);
        return new(rows.Select(ToDto).ToList(), count);
    }

    public async Task<List<object?>> GetRopeColumnValuesAsync(RopeFilterADto filter, RopeTableQuery page, string field, CancellationToken cancellationToken = default)
    {
        page.Validate();
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var values = await RopeTableQueries.Values(RopeTableQueries.Filter(FilterA(db, filter), page.Filters), field)
            .Distinct().Take(RopeReadLimits.MaximumChoiceRows + 1).ToListAsync(cancellationToken);
        if (values.Count > RopeReadLimits.MaximumChoiceRows) throw new RopeReadLimitException();
        return values;
    }

    public async Task<List<RopeOptionDto>> GetRopeOptionsAsync(RopeLookupMode mode, CancellationToken cancellationToken = default)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var query = db.Ropes.AsNoTracking();
        query = mode switch
        {
            RopeLookupMode.All => query,
            RopeLookupMode.Verified => query.Where(r => r.Verified),
            RopeLookupMode.Unverified => query.Where(r => !r.Verified),
            RopeLookupMode.WithSuggestions => query.Where(r => r.RopeEditSuggestions.Any()),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        var options = await query.OrderBy(r => r.Name).ThenBy(r => r.RopeId)
            .Select(r => new RopeOptionDto(r.RopeId, r.Name)).Take(RopeReadLimits.MaximumChoiceRows + 1).ToListAsync(cancellationToken);
        if (options.Count > RopeReadLimits.MaximumChoiceRows) throw new RopeReadLimitException();
        return options;
    }

    private IQueryable<Rope> FilterA(DataContext db, RopeFilterADto filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        IQueryable<Rope> ropes = CreateReadQuery(db);

        if (!filter.IncludeUnverified)
        {
            ropes = ropes.Where(r => r.Verified == true);
        }

        if (filter.RopeIds != null)
        {
            if (filter.RopeIds.Count == 0) return ropes.Where(r => false);
            ropes = ropes.Where(r => filter.RopeIds.Any(x => r.RopeId == x));
        }
        if (filter.BrandIds != null && filter.BrandIds.Any())
        {
            ropes = ropes.Where(r => filter.BrandIds.Any(x => r.Brand.BrandId == x));
        }
        if (filter.Categorys != null)
        {
            if (filter.Categorys.Count == 0) return ropes.Where(r => false);
            List<int> intCategorys = filter.Categorys.Select(x => (int)x).ToList(); //Have to do this because the EF Query Translator isn't yet capable of handling an enum inside an any query.
            ropes = ropes.Where(r => intCategorys.Any(c => (int)(r.Category) == c));
        }

        ropes = ropes
            .Where(r => filter.DiameterMin == null || filter.DiameterMin <= r.Diameter)
            .Where(r => filter.DiameterMax == null || filter.DiameterMax >= r.Diameter)
            .Where(r => filter.MassPerUnitLengthMin == null || filter.MassPerUnitLengthMin <= r.MassPerUnitLength)
            .Where(r => filter.MassPerUnitLengthMax == null || filter.MassPerUnitLengthMax >= r.MassPerUnitLength)
            .Where(r => filter.SheathPercentageMin == null || filter.SheathPercentageMin <= r.SheathPercentage)
            .Where(r => filter.SheathPercentageMax == null || filter.SheathPercentageMax >= r.SheathPercentage);

        return ropes;
    }

    private IQueryable<Rope> FilterB(DataContext db, RopeFilterDto filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        IQueryable<Rope> query = CreateReadQuery(db);

        if (!filter.IncludeUnverified)
            query = query.Where(r => r.Verified);

        if (filter.Name != null)
            query = query.Where(r => r.Name == filter.Name);

        if (filter.BrandName != null)
            query = query.Where(r => r.Brand.Name == filter.BrandName);

        if (!string.IsNullOrWhiteSpace(filter.CategoryName))
        {
            // Parse outside the SQL expression. Unknown names must not broaden results.
            var name = filter.CategoryName.Trim();
            var categoryName = Enum.GetNames<Category>().FirstOrDefault(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
            if (categoryName == null) return query.Where(r => false);
            var category = Enum.Parse<Category>(categoryName);
            query = query.Where(r => r.Category == category);
        }

        if (filter.DiameterMin.HasValue)
            query = query.Where(r => r.Diameter >= filter.DiameterMin.Value);

        if (filter.DiameterMax.HasValue)
            query = query.Where(r => r.Diameter <= filter.DiameterMax.Value);

        if (filter.MassPerUnitLengthMin.HasValue)
            query = query.Where(r => r.MassPerUnitLength >= filter.MassPerUnitLengthMin.Value);

        if (filter.MassPerUnitLengthMax.HasValue)
            query = query.Where(r => r.MassPerUnitLength <= filter.MassPerUnitLengthMax.Value);

        if (filter.AreaMin.HasValue)
            query = query.Where(r => r.Area >= filter.AreaMin.Value);

        if (filter.AreaMax.HasValue)
            query = query.Where(r => r.Area <= filter.AreaMax.Value);

        if (filter.SheathPercentageMin.HasValue)
            query = query.Where(r => r.SheathPercentage >= filter.SheathPercentageMin.Value);

        if (filter.SheathPercentageMax.HasValue)
            query = query.Where(r => r.SheathPercentage <= filter.SheathPercentageMax.Value);

        if (filter.SheathAreaMin.HasValue)
            query = query.Where(r => r.SheathArea >= filter.SheathAreaMin.Value);

        if (filter.SheathAreaMax.HasValue)
            query = query.Where(r => r.SheathArea <= filter.SheathAreaMax.Value);

        if (filter.SheathThicknessMin.HasValue)
            query = query.Where(r => r.SheathThickness >= filter.SheathThicknessMin.Value);

        if (filter.SheathThicknessMax.HasValue)
            query = query.Where(r => r.SheathThickness <= filter.SheathThicknessMax.Value);

        if (filter.CoreAreaMin.HasValue)
            query = query.Where(r => r.CoreArea >= filter.CoreAreaMin.Value);

        if (filter.CoreAreaMax.HasValue)
            query = query.Where(r => r.CoreArea <= filter.CoreAreaMax.Value);

        if (filter.CoreDiameterMin.HasValue)
            query = query.Where(r => r.CoreDiameter >= filter.CoreDiameterMin.Value);

        if (filter.CoreDiameterMax.HasValue)
            query = query.Where(r => r.CoreDiameter <= filter.CoreDiameterMax.Value);

        if (filter.ImpactForce55kgOneStrandMin.HasValue)
            query = query.Where(r => r.ImpactForce55kgOneStrand >= filter.ImpactForce55kgOneStrandMin.Value);

        if (filter.ImpactForce55kgOneStrandMax.HasValue)
            query = query.Where(r => r.ImpactForce55kgOneStrand <= filter.ImpactForce55kgOneStrandMax.Value);

        if (filter.ImpactForce80kgOneStrandMin.HasValue)
            query = query.Where(r => r.ImpactForce80kgOneStrand >= filter.ImpactForce80kgOneStrandMin.Value);

        if (filter.ImpactForce80kgOneStrandMax.HasValue)
            query = query.Where(r => r.ImpactForce80kgOneStrand <= filter.ImpactForce80kgOneStrandMax.Value);

        if (filter.ImpactForce80kgTwoStrandMin.HasValue)
            query = query.Where(r => r.ImpactForce80kgTwoStrand >= filter.ImpactForce80kgTwoStrandMin.Value);

        if (filter.ImpactForce80kgTwoStrandMax.HasValue)
            query = query.Where(r => r.ImpactForce80kgTwoStrand <= filter.ImpactForce80kgTwoStrandMax.Value);

        if (filter.StaticElongation80kgOneStrandMin.HasValue)
            query = query.Where(r => r.StaticElongation80kgOneStrand >= filter.StaticElongation80kgOneStrandMin.Value);

        if (filter.StaticElongation80kgOneStrandMax.HasValue)
            query = query.Where(r => r.StaticElongation80kgOneStrand <= filter.StaticElongation80kgOneStrandMax.Value);

        if (filter.StaticElongation80kgTwoStrandMin.HasValue)
            query = query.Where(r => r.StaticElongation80kgTwoStrand >= filter.StaticElongation80kgTwoStrandMin.Value);

        if (filter.StaticElongation80kgTwoStrandMax.HasValue)
            query = query.Where(r => r.StaticElongation80kgTwoStrand <= filter.StaticElongation80kgTwoStrandMax.Value);

        if (filter.DynamicElongation55kgOneStrandMin.HasValue)
            query = query.Where(r => r.DynamicElongation55kgOneStrand >= filter.DynamicElongation55kgOneStrandMin.Value);

        if (filter.DynamicElongation55kgOneStrandMax.HasValue)
            query = query.Where(r => r.DynamicElongation55kgOneStrand <= filter.DynamicElongation55kgOneStrandMax.Value);

        if (filter.DynamicElongation80kgOneStrandMin.HasValue)
            query = query.Where(r => r.DynamicElongation80kgOneStrand >= filter.DynamicElongation80kgOneStrandMin.Value);

        if (filter.DynamicElongation80kgOneStrandMax.HasValue)
            query = query.Where(r => r.DynamicElongation80kgOneStrand <= filter.DynamicElongation80kgOneStrandMax.Value);

        if (filter.DynamicElongation80kgTwoStrandMin.HasValue)
            query = query.Where(r => r.DynamicElongation80kgTwoStrand >= filter.DynamicElongation80kgTwoStrandMin.Value);

        if (filter.DynamicElongation80kgTwoStrandMax.HasValue)
            query = query.Where(r => r.DynamicElongation80kgTwoStrand <= filter.DynamicElongation80kgTwoStrandMax.Value);

        if (filter.DropsBeforeBreak55kgOneStrandMin.HasValue)
            query = query.Where(r => r.DropsBeforeBreak55kgOneStrand >= filter.DropsBeforeBreak55kgOneStrandMin.Value);

        if (filter.DropsBeforeBreak55kgOneStrandMax.HasValue)
            query = query.Where(r => r.DropsBeforeBreak55kgOneStrand <= filter.DropsBeforeBreak55kgOneStrandMax.Value);

        if (filter.DropsBeforeBreak80kgOneStrandMin.HasValue)
            query = query.Where(r => r.DropsBeforeBreak80kgOneStrand >= filter.DropsBeforeBreak80kgOneStrandMin.Value);

        if (filter.DropsBeforeBreak80kgOneStrandMax.HasValue)
            query = query.Where(r => r.DropsBeforeBreak80kgOneStrand <= filter.DropsBeforeBreak80kgOneStrandMax.Value);

        if (filter.DropsBeforeBreak80kgTwoStrandMin.HasValue)
            query = query.Where(r => r.DropsBeforeBreak80kgTwoStrand >= filter.DropsBeforeBreak80kgTwoStrandMin.Value);

        if (filter.DropsBeforeBreak80kgTwoStrandMax.HasValue)
            query = query.Where(r => r.DropsBeforeBreak80kgTwoStrand <= filter.DropsBeforeBreak80kgTwoStrandMax.Value);

        if (filter.SheathSlippageMin.HasValue)
            query = query.Where(r => r.SheathSlippage >= filter.SheathSlippageMin.Value);

        if (filter.SheathSlippageMax.HasValue)
            query = query.Where(r => r.SheathSlippage <= filter.SheathSlippageMax.Value);

        return query;
    }
}
