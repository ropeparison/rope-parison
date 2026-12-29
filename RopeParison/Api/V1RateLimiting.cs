using Microsoft.AspNetCore.Builder;
using System.Globalization;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RopeParison.Protocol.Http.V1;

namespace RopeParison.Api;

public sealed class V1RateLimitSettings
{
    public int WindowSeconds { get; set; } = 60;
    public int ReadPermits { get; set; } = 120;
    public int SubmissionPermits { get; set; } = 10;
    public int ModerationPermits { get; set; } = 10;
    public int ConcurrentRequests { get; set; } = 64;
    public void Validate()
    {
        if (WindowSeconds is < 1 or > 3600 || ReadPermits is < 1 or > 100000 || SubmissionPermits is < 1 or > 100000 || ModerationPermits is < 1 or > 100000 || ConcurrentRequests is < 1 or > 10000)
            throw new ArgumentOutOfRangeException(nameof(V1RateLimitSettings), "API rate-limit settings must use positive bounded values.");
    }
}

public static class V1RateLimiting
{
    public const string ReadPolicy = "v1-read";
    public const string SubmissionPolicy = "v1-submission";
    public const string ModerationPolicy = "v1-moderation";
    public static string Policy(string operation) => operation switch
    {
        "queryModeration" or "verifyRope" or "deleteRope" or "approveSubmission" or "rejectSubmission" => ModerationPolicy,
        "createRopeSubmission" or "editRopeSubmission" => SubmissionPolicy,
        _ => ReadPolicy
    };

    public static IServiceCollection AddV1RateLimiting(this IServiceCollection services, IConfiguration configuration) =>
        services.AddV1RateLimiting(configuration.GetSection("Api:RateLimits").Get<V1RateLimitSettings>() ?? new());

    public static IServiceCollection AddV1RateLimiting(this IServiceCollection services, V1RateLimitSettings settings)
    {
        settings.Validate();
        return services.AddRateLimiter(options =>
        {
            // Global concurrency only covers API paths, leaving Blazor/static assets alone.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(c => c.Request.Path.StartsWithSegments("/api/v1")
                ? RateLimitPartition.GetConcurrencyLimiter("api-v1", _ => new ConcurrencyLimiterOptions { PermitLimit = settings.ConcurrentRequests, QueueLimit = 0 })
                : RateLimitPartition.GetNoLimiter("outside-api"));
            AddPolicy(options, ReadPolicy, settings.ReadPermits, settings.WindowSeconds);
            AddPolicy(options, SubmissionPolicy, settings.SubmissionPermits, settings.WindowSeconds);
            AddPolicy(options, ModerationPolicy, settings.ModerationPermits, settings.WindowSeconds);
            options.OnRejected = async (rejected, token) =>
            {
                var c = rejected.HttpContext;
                var seconds = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry) ? Math.Max(1, (int)Math.Ceiling(retry.TotalSeconds)) : 1;
                c.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                c.Response.ContentType = "application/problem+json";
                c.Response.Headers.CacheControl = "no-store";
                c.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
                var problem = new ApiProblem("about:blank", "Too many requests", 429, "rate_limit_exceeded", "Wait before trying this request again.", c.TraceIdentifier);
                await JsonSerializer.SerializeAsync(c.Response.Body, problem, new JsonSerializerOptions(JsonSerializerDefaults.Web), token);
            };
        });
    }

    private static void AddPolicy(RateLimiterOptions options, string name, int permits, int seconds) => options.AddPolicy(name, c =>
        RateLimitPartition.GetFixedWindowLimiter(ClientKey(c), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits, Window = TimeSpan.FromSeconds(seconds), QueueLimit = 0, AutoReplenishment = true
        }));

    // Header values and submitted credentials never select or reset a partition.
    internal static string ClientKey(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address?.IsIPv4MappedToIPv6 == true) address = address.MapToIPv4();
        return address?.ToString() ?? "unknown-peer";
    }
}
