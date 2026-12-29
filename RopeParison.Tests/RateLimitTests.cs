using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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

    [Theory]
    [InlineData(true, null, "203.0.113.7:50123", "203.0.113.7")]
    [InlineData(true, null, "198.51.100.9, 203.0.113.7:50123", "203.0.113.7")] // The caller wrote the first entry.
    [InlineData(true, null, "[2001:db8::7]:50123", "2001:db8::7")]
    [InlineData(true, null, null, "169.254.130.1")]
    [InlineData(true, null, "not-an-address", "169.254.130.1")]
    [InlineData(true, "true", "203.0.113.7", "169.254.130.1")] // The platform switch handles it; do not run twice.
    [InlineData(false, null, "203.0.113.7", "169.254.130.1")]
    public async Task App_Service_client_address_uses_only_the_entry_added_by_the_proxy(bool appService, string? platformSwitch, string? header, string expected)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["WEBSITE_SITE_NAME"] = appService ? "test-site" : null, ["FORWARDEDHEADERS_ENABLED"] = platformSwitch
        }).Build();
        using var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        var app = new ApplicationBuilder(services);
        app.UseAppServiceClientAddress(configuration);
        string? key = null;
        app.Run(c => { key = V1RateLimiting.ClientKey(c); return Task.CompletedTask; });
        var context = new DefaultHttpContext { RequestServices = services };
        context.Connection.RemoteIpAddress = IPAddress.Parse("169.254.130.1"); // Not loopback, so trust must be explicit.
        if (header != null) context.Request.Headers["X-Forwarded-For"] = header;
        await app.Build()(context);
        Assert.Equal(expected, key);
    }

    [Theory, InlineData(true), InlineData(false)]
    public async Task Http_rate_budgets_belong_to_each_visitor_on_App_Service(bool appService)
    {
        await using var host = await HttpHost.Start(limits: new() { ReadPermits = 2 }, appService: appService);
        async Task<int> Read(string forwarded)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/metadata");
            request.Headers.Add("X-Forwarded-For", forwarded);
            using var response = await host.Client.SendAsync(request);
            return (int)response.StatusCode;
        }
        Assert.Equal(200, await Read("203.0.113.7:1001"));
        Assert.Equal(200, await Read("198.51.100.1, 203.0.113.7:1002"));
        Assert.Equal(429, await Read("198.51.100.2, 203.0.113.7:1003")); // Invented entries and new ports gain nothing.
        Assert.Equal(appService ? 200 : 429, await Read("203.0.113.8:1001"));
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
