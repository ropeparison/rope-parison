using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;
using RopeParison.Logic.Http.V1;
using RopeParison.Logic.Services;
using RopeParison.Protocol;
using RopeParison.Protocol.Http.V1;

namespace RopeParison.Api;

public static class V1Endpoints
{
    public const int MaximumBodyBytes = 65536;
    private static readonly JsonSerializerOptions ResponseJson = new(JsonSerializerDefaults.Web);

    public static void MapV1Api(this WebApplication app)
    {
        app.MapGet("/api/v1/openapi.json", () => Results.Json(V1OpenApi.Create(((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints)), ResponseJson)).RequireRateLimiting(V1RateLimiting.ReadPolicy);
        var api = app.MapGroup("/api/v1");
        Get<ApiMetadataResponse>(api, "/metadata", "getMetadata", _ => Task.FromResult<object?>(V1Metadata.Create()));
        Get<BrandResponse[]>(api, "/brands", "getBrands", async c => (await Brands(c).GetAllBrandsAsync(c.RequestAborted)).Select(b => new BrandResponse(b.BrandId, b.Name ?? "")).ToArray());
        Get<RopeOptionResponse[]>(api, "/ropes/options", "getRopeOptions", async c => (await Ropes(c).GetRopeOptionsAsync(IncludeUnverified(c) ? RopeLookupMode.All : RopeLookupMode.Verified, c.RequestAborted)).Select(r => new RopeOptionResponse(r.RopeId, r.Name ?? "")).ToArray());
        Get<RopeResponse>(api, "/ropes/{id}", "getRope", async c =>
        {
            var id = Id(c);
            var includeUnverified = IncludeUnverified(c);
            var page = await Ropes(c).GetRopesPageAsync(new RopeFilterADto { RopeIds = new() { id }, IncludeUnverified = includeUnverified }, new RopeTableQuery { Take = 1 }, c.RequestAborted);
            return V1RopeMapper.Read(page.Items.SingleOrDefault() ?? throw new RopeNotFoundException(id));
        });
        Post<RopePageRequest, RopePageResponse>(api, "/ropes/query", "queryRopes", async (c, r) =>
        {
            var page = V1ReadMapper.Page(r);
            var result = await Ropes(c).GetRopesPageAsync(V1ReadMapper.Selection(r.Selection), page, c.RequestAborted);
            return new RopePageResponse(result.Items.Select(V1RopeMapper.Read).ToArray(), result.TotalCount, r.Skip, r.Take);
        });
        Post<RopeSeriesRequest, RopeSeriesResponse>(api, "/ropes/series", "getRopeSeries", async (c, r) => new RopeSeriesResponse((await Ropes(c).GetRopes_FilteredAAsync(V1ReadMapper.Selection(r.Selection), c.RequestAborted)).Select(V1RopeMapper.Read).ToArray()));
        Post<CreateRopeSubmissionRequest, SubmissionAcceptedResponse>(api, "/ropes/submissions", "createRopeSubmission", async (c, r) =>
        {
            var rope = V1RopeMapper.Create(r, await ResolveBrand(c, r.Values));
            c.RequestAborted.ThrowIfCancellationRequested();
            await Ropes(c).AddRopeAsync(rope, c.RequestAborted);
            return new SubmissionAcceptedResponse(true);
        }, 202);
        Get<SubmissionResponse[]>(api, "/ropes/{id}/submissions", "getRopeSubmissions", async c =>
        {
            var id = Id(c);
            var rope = await Ropes(c).GetRopeById_IncEditSuggestionsAsync(id, c.RequestAborted);
            return rope.Verified ? V1RopeMapper.Moderate(rope).Submissions : throw new RopeNotFoundException(id);
        });
        Post<EditRopeSubmissionRequest, SubmissionAcceptedResponse>(api, "/ropes/{id}/submissions", "editRopeSubmission", async (c, r) =>
        {
            var current = await Ropes(c).GetRopeByIdAsync(Id(c), c.RequestAborted);
            var proposal = V1RopeMapper.Proposal(r, current, await ResolveBrand(c, r.Values));
            c.RequestAborted.ThrowIfCancellationRequested();
            return new SubmissionAcceptedResponse(await Ropes(c).SubmitRopeEditSuggestionAsync(current, proposal, c.RequestAborted));
        }, 202);
        Post<ModerationQueryRequest, ModerationPageResponse>(api, "/moderation/query", "queryModeration", async (c, r) =>
        {
            var page = V1ReadMapper.Page(new() { Skip = r.Skip, Take = r.Take });
            return V1RopeMapper.ModerationPage(await Ropes(c).GetModerationPageAsync(page, r.Credentials.Password, c.RequestAborted), r.Skip, r.Take);
        });
        Post<VerifyRopeRequest, object>(api, "/moderation/ropes/{id}/verify", "verifyRope", async (c, r) =>
        {
            await Ropes(c).VerifyRopeAsync(Id(c), VersionToken.Decode(r.ExpectedVersion), r.Credentials.Password, c.RequestAborted);
            return null;
        }, 204);
        Post<DeleteRopeRequest, object>(api, "/moderation/ropes/{id}/delete", "deleteRope", async (c, r) =>
        {
            await Ropes(c).RemoveRopeAsync(Id(c), VersionToken.Decode(r.ExpectedVersion), r.Credentials.Password, c.RequestAborted);
            return null;
        }, 204);
        Post<ApproveSubmissionRequest, object>(api, "/moderation/submissions/{id}/approve", "approveSubmission", async (c, r) =>
        {
            await Ropes(c).ApproveSubmissionAsync(Id(c), VersionToken.Decode(r.ExpectedVersion), r.Credentials.Password, c.RequestAborted);
            return null;
        }, 204);
        Post<RejectSubmissionRequest, object>(api, "/moderation/submissions/{id}/reject", "rejectSubmission", async (c, r) =>
        {
            await Ropes(c).DeleteRopeEditSuggestionAsync(Id(c), r.Credentials.Password, c.RequestAborted);
            return null;
        }, 204);
        // Prevent the Blazor SPA fallback from answering unknown API paths with HTML.
        api.MapFallback("/{**path}", (HttpContext c) => Results.Json(new ApiProblem("about:blank", "Not found", 404, "not_found", "The requested API route was not found.", c.TraceIdentifier), ResponseJson, "application/problem+json", 404)).RequireRateLimiting(V1RateLimiting.ReadPolicy);
    }

    private static void Get<T>(RouteGroupBuilder api, string path, string name, Func<HttpContext, Task<object?>> operation) =>
        api.MapGet(path, (Delegate)((HttpContext c) => Execute(c, () => operation(c), 200))).WithName(name).RequireRateLimiting(V1RateLimiting.Policy(name))
            .WithMetadata(new V1Operation("GET", path, name, null, typeof(T), 200));

    private static void Post<TRequest, TResponse>(RouteGroupBuilder api, string path, string name, Func<HttpContext, TRequest, Task<object?>> operation, int status = 200) where TRequest : class =>
        api.MapPost(path, (Delegate)((HttpContext c) => Execute(c, async () =>
        {
            var request = await ReadBody<TRequest>(c);
            c.RequestAborted.ThrowIfCancellationRequested();
            return await operation(c, request);
        }, status))).WithName(name).RequireRateLimiting(V1RateLimiting.Policy(name)).WithMetadata(new V1Operation("POST", path, name, typeof(TRequest), status == 204 ? null : typeof(TResponse), status));

    private static async Task<IResult> Execute(HttpContext c, Func<Task<object?>> operation, int status)
    {
        c.Response.Headers.CacheControl = "no-store";
        try
        {
            var name = c.GetEndpoint()?.Metadata.GetMetadata<V1Operation>()?.Name;
            if (name != "getRope" && name != "getRopeOptions" && c.Request.Query.Count != 0)
                throw new ApiContractException("query", "This operation does not accept query parameters.");
            var result = await operation();
            return status == 204 ? Results.NoContent() : Results.Json(result, ResponseJson, statusCode: status);
        }
        catch (OperationCanceledException) when (c.RequestAborted.IsCancellationRequested) { throw; }
        catch (Exception e)
        {
            var problem = e is V1TransportException t
                ? new ApiProblem("about:blank", t.Title, t.Status, t.Code, t.Message, c.TraceIdentifier)
                : e is BadHttpRequestException b && b.StatusCode == 413
                    ? new ApiProblem("about:blank", "Body too large", 413, "body_too_large", "Use a request body of at most 65536 bytes.", c.TraceIdentifier)
                    : V1ErrorMapper.Map(e, c.TraceIdentifier);
            if (problem.Status == 500) c.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("RopeParison.Api").LogError("API request failed. Trace {TraceId}; exception type {ExceptionType}", c.TraceIdentifier, e.GetType().Name);
            return Results.Json(problem, ResponseJson, "application/problem+json", problem.Status);
        }
    }

    private static async Task<T> ReadBody<T>(HttpContext c) where T : class
    {
        if (!Microsoft.Net.Http.Headers.MediaTypeHeaderValue.TryParse(c.Request.ContentType, out var media) || !media.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase) || (media.Charset.HasValue && !media.Charset.Equals("utf-8", StringComparison.OrdinalIgnoreCase)))
            throw new V1TransportException(415, "Unsupported media type", "unsupported_media_type", "Use application/json with UTF-8 encoding.");
        if (c.Request.ContentLength > MaximumBodyBytes) throw TooLarge();
        // Bounded even for chunked/unknown Content-Length; no request body is logged.
        var bytes = new byte[MaximumBodyBytes + 1];
        var length = 0;
        while (length < bytes.Length)
        {
            var read = await c.Request.Body.ReadAsync(bytes.AsMemory(length), c.RequestAborted);
            if (read == 0) break;
            length += read;
        }
        if (length > MaximumBodyBytes) throw TooLarge();
        return JsonSerializer.Deserialize<T>(bytes.AsSpan(0, length), ApiJson.CreateRequestOptions()) ?? throw new ApiContractException("body", "Provide a JSON request object.");
    }

    private static V1TransportException TooLarge() => new(413, "Body too large", "body_too_large", "Use a request body of at most 65536 bytes.");
    private static int Id(HttpContext c) => int.TryParse(c.Request.RouteValues["id"]?.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : throw new ApiContractException("id", "Use a positive record ID.");
    private static bool IncludeUnverified(HttpContext c)
    {
        foreach (var key in c.Request.Query.Keys)
            if (key != "includeUnverified") throw new ApiContractException("query", "Use only includeUnverified in this query.");
        if (!c.Request.Query.TryGetValue("includeUnverified", out var values)) return false;
        return values.Count == 1 && bool.TryParse(values[0], out var value) ? value : throw new ApiContractException("includeUnverified", "Use true or false once.");
    }
    private static IRopeService Ropes(HttpContext c) => c.RequestServices.GetRequiredService<IRopeService>();
    private static IBrandService Brands(HttpContext c) => c.RequestServices.GetRequiredService<IBrandService>();
    private static async Task<BrandDto> ResolveBrand(HttpContext c, RopeValues values)
    {
        if (values == null || values.BrandId <= 0) throw new ApiContractException("values.brandId", "Select an existing brand.");
        var brand = await Brands(c).GetBrandByIdAsync(values.BrandId, c.RequestAborted);
        if (brand.BrandId != values.BrandId) throw new ApiContractException("values.brandId", "Select an existing brand.");
        return brand;
    }
}

public sealed record V1Operation(string Method, string Path, string Name, Type? Request, Type? Response, int Status);
internal sealed class V1TransportException(int status, string title, string code, string detail) : Exception(detail)
{
    public int Status { get; } = status;
    public string Title { get; } = title;
    public string Code { get; } = code;
}
