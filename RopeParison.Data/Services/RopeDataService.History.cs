using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using RopeParison.Data.Model;
using RopeParison.Protocol;

namespace RopeParison.Data.Services;

public partial class RopeDataService
{
    private static readonly JsonSerializerOptions HistoryJson = new() { Converters = { new JsonStringEnumConverter() } };
    private static readonly RopeProperty[] HistoryFields = Enum.GetValues<RopeProperty>();

    public async Task<RopeHistoryPageDto> GetHistoryAsync(int skip, int take, CancellationToken cancellationToken = default)
    {
        new RopeTableQuery { Skip = skip, Take = take }.Validate();
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var count = await db.RopeHistory.CountAsync(cancellationToken);
        var entries = await db.RopeHistory.AsNoTracking().OrderByDescending(h => h.RopeHistoryEntryId)
            .Skip(skip).Take(take).ToListAsync(cancellationToken);
        return new(entries.Select(h => new RopeHistoryEntryDto(h.RopeHistoryEntryId, DateTime.SpecifyKind(h.OccurredAtUtc, DateTimeKind.Utc),
            h.Action, h.RopeId, h.RopeName, h.SubmissionId,
            JsonSerializer.Deserialize<List<RopeHistoryChange>>(h.Changes, HistoryJson)!)).ToList(), count);
    }

    // Callers save the entry in the same transaction as the change it describes.
    private static void Record(DataContext db, RopeHistoryAction action, int ropeId, string? ropeName, Guid? submissionId, IEnumerable<RopeHistoryChange> changes) =>
        db.RopeHistory.Add(new RopeHistoryEntry
        {
            Action = action, RopeId = ropeId, RopeName = ropeName ?? "", SubmissionId = submissionId,
            Changes = JsonSerializer.Serialize(changes, HistoryJson)
        });

    // Needs Brand to be loaded.
    private static Dictionary<RopeProperty, string?> HistoryValues(Rope rope) => HistoryFields.ToDictionary(f => f, f => f switch
    {
        RopeProperty.Brand => rope.Brand.Name,
        RopeProperty.Category => rope.Category.ToDto().DisplayName,
        _ => HistoryText(rope, f)
    });

    private static List<RopeHistoryChange> Differences(Dictionary<RopeProperty, string?> before, Dictionary<RopeProperty, string?> after, params IEnumerable<RopeProperty> always) =>
        HistoryFields.Where(f => before[f] != after[f] || always.Contains(f)).Select(f => new RopeHistoryChange(f, before[f], after[f])).ToList();

    private static async Task<List<RopeHistoryChange>> ProposedChangesAsync(DataContext db, Rope rope, IReadOnlyCollection<RopeEditSuggestion> submission, CancellationToken cancellationToken)
    {
        var current = HistoryValues(rope);
        var brandId = submission.FirstOrDefault(s => s.RopeProperty == RopeProperty.Brand)?.BrandId;
        var brand = brandId == null ? null : await db.Brands.Where(b => b.BrandId == brandId).Select(b => b.Name).SingleOrDefaultAsync(cancellationToken);
        return submission.OrderBy(s => s.RopeProperty).Select(s => new RopeHistoryChange(s.RopeProperty, current[s.RopeProperty], s.RopeProperty switch
        {
            RopeProperty.Brand => brand,
            RopeProperty.Category => s.Category?.ToDto().DisplayName,
            _ => HistoryText(s, s.RopeProperty)
        })).ToList();
    }

    private static string? HistoryText(object source, RopeProperty field) =>
        source.GetType().GetProperty(field.ToString())!.GetValue(source) is { } value ? Convert.ToString(value, CultureInfo.InvariantCulture) : null;
}
