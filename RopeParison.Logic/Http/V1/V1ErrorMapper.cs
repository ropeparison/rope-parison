using RopeParison.Protocol;
using RopeParison.Protocol.Http.V1;

namespace RopeParison.Logic.Http.V1;

public static class V1ErrorMapper
{
    public static ApiProblem Map(Exception error, string traceId) => error switch
    {
        System.Text.Json.JsonException => Problem(400, "Invalid request", "invalid_request", "Provide a valid v1 JSON request body.", traceId),
        ApiContractException e => Problem(400, "Invalid request", "invalid_request", "Correct the request fields.", traceId, e.Errors),
        FluentValidation.ValidationException e => Problem(400, "Validation failed", "validation_failed", "Correct the rope values.", traceId,
            e.Errors.GroupBy(e => Field(e.PropertyName)).ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray())),
        UnauthorizedAccessException => Problem(403, "Forbidden", "forbidden", "The moderator credential was not accepted.", traceId),
        SubmissionNotFoundException => Problem(404, "Not found", "not_found", "The requested submission was not found.", traceId),
        SubmissionTargetMismatchException => Problem(409, "Conflict", "submission_target_mismatch", "Refresh the submission and its target rope.", traceId),
        RopeNotFoundException => Problem(404, "Not found", "not_found", "The requested record was not found.", traceId),
        RopeConflictException => Problem(409, "Conflict", "stale_version", "Refresh the rope and review its current values before trying again.", traceId),
        PendingEditLimitException => Problem(409, "Conflict", "pending_edit_limit", "This rope has too many edits waiting for review. Try again after a moderator has reviewed some of them.", traceId),
        DuplicateRopeNameException => Problem(409, "Conflict", "duplicate_name", "A rope with this name already exists.", traceId),
        RopeReadLimitException => Problem(422, "Selection too large", "read_limit_exceeded", "Narrow the selection; no partial result was returned.", traceId),
        _ => Problem(500, "Request failed", "internal_error", "The request could not be completed.", traceId)
    };

    private static ApiProblem Problem(int status, string title, string code, string detail, string traceId,
        IReadOnlyDictionary<string, string[]>? errors = null) => new("about:blank", title, status, code, detail, traceId, errors);

    private static string Field(string property)
    {
        var root = property.Split('.')[0];
        if (Enum.TryParse<RopeProperty>(root, out var field)) return "values." + V1Fields.ForProperty(field);
        return "values";
    }
}
