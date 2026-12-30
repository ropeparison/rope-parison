using RopeParison.Protocol;

namespace RopeParison.Data.Model;

// Append-only. There are no foreign keys, so an entry outlives the rope, brand and submission it describes.
// Moderators share a password, so nobody's identity is known or stored.
public class RopeHistoryEntry
{
    public long RopeHistoryEntryId { get; set; }
    public DateTime OccurredAtUtc { get; private set; } // Set by SQL Server.
    public RopeHistoryAction Action { get; set; }
    public int RopeId { get; set; }
    public string RopeName { get; set; } = "";
    public Guid? SubmissionId { get; set; }
    public string Changes { get; set; } = "[]"; // JSON list of RopeHistoryChange.
}
