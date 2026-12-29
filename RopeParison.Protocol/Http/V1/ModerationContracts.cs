using System.Text.Json;

namespace RopeParison.Protocol.Http.V1;

public sealed class ModeratorCredentials
{
    public required string Password { get; init; }
    public override string ToString() => "ModeratorCredentials { Password = [redacted] }";
}

public sealed record VerifyRopeRequest
{
    public required string ExpectedVersion { get; init; }
    public required ModeratorCredentials Credentials { get; init; }
}

public sealed record DeleteRopeRequest
{
    public required string ExpectedVersion { get; init; }
    public required ModeratorCredentials Credentials { get; init; }
}

public sealed record ApproveSubmissionRequest
{
    public required string ExpectedVersion { get; init; }
    public required ModeratorCredentials Credentials { get; init; }
}

// Existing rejection does not modify the rope and does not check its rowversion.
public sealed record RejectSubmissionRequest
{
    public required ModeratorCredentials Credentials { get; init; }
}

public sealed record ModerationQueryRequest
{
    public int Skip { get; init; }
    public int Take { get; init; } = 50;
    public required ModeratorCredentials Credentials { get; init; }
}

// Id is the lowest suggestion-row ID (the existing backend action anchor).
// GroupId is null for legacy single-field suggestions; neither is a durable audit ID.
public sealed record SubmissionResponse(int Id, Guid? GroupId, int RopeId, string ExpectedVersion,
    IReadOnlyList<SubmissionChangeResponse> Changes);
public sealed record SubmissionChangeResponse(string Field, JsonElement Current, JsonElement Proposed);
public sealed record ModerationRopeResponse(RopeResponse Rope, IReadOnlyList<SubmissionResponse> Submissions);

public sealed record ModerationPageResponse(IReadOnlyList<ModerationRopeResponse> Items, int TotalCount, int Skip, int Take);
