using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Http;
using RopeParison.Api;
using RopeParison.Logic.Services;
using RopeParison.Protocol.Http.V1;
using Xunit;

namespace RopeParison.Tests;

public sealed partial class SqlApprovalTests
{
    [Theory]
    [InlineData("window")]
    [InlineData("read")]
    [InlineData("submission")]
    [InlineData("moderation")]
    [InlineData("concurrency")]
    [InlineData("hugeWindow")]
    public void Rate_settings_reject_invalid_budgets(string setting)
    {
        var settings = new V1RateLimitSettings();
        if (setting == "window") settings.WindowSeconds = 0;
        if (setting == "read") settings.ReadPermits = 0;
        if (setting == "submission") settings.SubmissionPermits = -1;
        if (setting == "moderation") settings.ModerationPermits = 0;
        if (setting == "concurrency") settings.ConcurrentRequests = 0;
        if (setting == "hugeWindow") settings.WindowSeconds = 3601;
        Assert.Throws<ArgumentOutOfRangeException>(() => settings.Validate());
    }

    [Fact]
    public void Rate_partition_uses_normalized_peer_IP_and_ignores_forwarded_headers()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("::ffff:127.0.0.1");
        Assert.Equal("127.0.0.1", V1RateLimiting.ClientKey(context));
        context.Request.Headers["X-Forwarded-For"] = "203.0.113.7";
        context.Request.Headers["Forwarded"] = "for=203.0.113.8";
        Assert.Equal("127.0.0.1", V1RateLimiting.ClientKey(context));
        context.Connection.RemoteIpAddress = null;
        Assert.Equal("unknown-peer", V1RateLimiting.ClientKey(context));
    }

    [Fact]
    public async Task Http_rate_budgets_are_separate_shared_across_routes_and_reject_before_handlers()
    {
        await using var host = await HttpHost.Start(limits: new() { ReadPermits = 2, SubmissionPermits = 2, ModerationPermits = 1 });
        var c = host.Client;
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/v1/metadata")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/v1/openapi.json")).StatusCode);
        var rejected = await c.GetAsync("/api/v1/brands"); // No brand service registered; rejection must precede handler.
        await Problem(rejected, 429, "rate_limit_exceeded");
        Assert.True(rejected.Headers.RetryAfter!.Delta!.Value.TotalSeconds > 0);
        Assert.Equal("no-store", rejected.Headers.CacheControl!.ToString());
        await Problem(await Json(c, "/ropes/submissions", "{}"), 400, "invalid_request");
        await Problem(await Json(c, "/ropes/1/submissions", "{}"), 400, "invalid_request");
        await Problem(await Json(c, "/ropes/submissions", "{}"), 429, "rate_limit_exceeded");
        await Problem(await Json(c, "/moderation/query", "{}"), 400, "invalid_request");
        var fakeForwarding = new HttpRequestMessage(HttpMethod.Post, "/api/v1/moderation/ropes/1/verify") { Content = new StringContent("{}", Encoding.UTF8, "application/json") };
        fakeForwarding.Headers.Add("X-Forwarded-For", "203.0.113.7");
        await Problem(await c.SendAsync(fakeForwarding), 429, "rate_limit_exceeded");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/outside-api")).StatusCode);
    }

    [Fact]
    public async Task Http_global_concurrency_limit_releases_permit_after_cancellation()
    {
        var service = System.Reflection.DispatchProxy.Create<IRopeService, CancelledReadProxy>();
        var proxy = (CancelledReadProxy)service;
        await using var host = await HttpHost.Start(service: service, limits: new() { ConcurrentRequests = 1 });
        using var cancellation = new CancellationTokenSource();
        var active = host.Client.PostAsJsonAsync("/api/v1/ropes/query", new RopePageRequest(), cancellation.Token);
        await proxy.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var rejected = await host.Client.GetAsync("/api/v1/metadata");
        await Problem(rejected, 429, "rate_limit_exceeded");
        Assert.Equal(TimeSpan.FromSeconds(1), rejected.Headers.RetryAfter!.Delta);
        Assert.Equal(HttpStatusCode.OK, (await host.Client.GetAsync("/outside-api")).StatusCode);
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => active);
        await proxy.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));
        // Wait for middleware disposal after the cancelled handler; no fixed sleep.
        var deadline = DateTime.UtcNow.AddSeconds(5);
        HttpResponseMessage response;
        do { response = await host.Client.GetAsync("/api/v1/metadata"); if (response.StatusCode == HttpStatusCode.OK) break; response.Dispose(); await Task.Yield(); } while (DateTime.UtcNow < deadline);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [SqlServerFact]
    public async Task Http_submission_rate_rejection_does_not_create_another_record()
    {
        using var f = new SqlFixture();
        await using var host = await HttpHost.Start(f, limits: new() { SubmissionPermits = 1 });
        var values = Values(await f.Data.GetRopeByIdAsync(f.RopeId));
        Assert.Equal(HttpStatusCode.Accepted, (await host.Client.PostAsJsonAsync("/api/v1/ropes/submissions", new CreateRopeSubmissionRequest { Values = values with { Name = "Rate accepted rope" } })).StatusCode);
        await Problem(await host.Client.PostAsJsonAsync("/api/v1/ropes/submissions", new CreateRopeSubmissionRequest { Values = values with { Name = "Rate rejected rope" } }), 429, "rate_limit_exceeded");
        Assert.Equal(2, (await f.Data.GetRopes_AllAsync()).Count);
    }
}
