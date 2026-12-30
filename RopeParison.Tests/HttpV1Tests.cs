using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using RopeParison.Api;
using RopeParison.Data.Model;
using RopeParison.Data.Services;
using RopeParison.Logic.Http.V1;
using RopeParison.Logic.Services;
using RopeParison.Protocol;
using RopeParison.Protocol.Http.V1;
using Xunit;

namespace RopeParison.Tests;

public sealed partial class SqlApprovalTests
{
    private sealed class HttpHost : IAsyncDisposable
    {
        private readonly WebApplication app;
        public HttpClient Client { get; }
        private HttpHost(WebApplication app) { this.app = app; Client = new() { BaseAddress = new Uri(app.Urls.Single()) }; }
        public static async Task<HttpHost> Start(SqlFixture? fixture = null, IRopeService? service = null, V1RateLimitSettings? limits = null, bool appService = false)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            if (fixture != null)
            {
                builder.Services.AddSingleton<IRopeService>(fixture.Service);
                builder.Services.AddSingleton<IBrandService>(new BrandService(new BrandDataService(fixture)));
            }
            if (service != null) builder.Services.AddSingleton(service);
            builder.Services.AddV1RateLimiting(limits ?? new V1RateLimitSettings { ReadPermits = 1000, SubmissionPermits = 1000, ModerationPermits = 1000 });
            if (appService) builder.Configuration["WEBSITE_SITE_NAME"] = "test-site";
            var app = builder.Build();
            app.UseAppServiceClientAddress(app.Configuration);
            app.UseRouting();
            app.UseRateLimiter();
            app.MapV1Api();
            app.MapGet("/outside-api", () => "Outside API");
            await app.StartAsync();
            return new HttpHost(app);
        }
        public async ValueTask DisposeAsync() { Client.Dispose(); await app.DisposeAsync(); }
    }
    private static async Task<ApiProblem> Problem(HttpResponseMessage response, int status, string code)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var problem = (await response.Content.ReadFromJsonAsync<ApiProblem>())!;
        Assert.Equal(code, problem.Code);
        Assert.Equal(status, problem.Status);
        Assert.NotEmpty(problem.TraceId);
        return problem;
    }
    private static Task<HttpResponseMessage> Json(HttpClient client, string path, string body) => client.PostAsync("/api/v1" + path, new StringContent(body, Encoding.UTF8, "application/json"));
    private static object Credentials(string password) => new { password };
    private static RopeValues Values(RopeDto rope)
    {
        var read = V1RopeMapper.Read(rope).Values;
        var json = JsonSerializer.SerializeToNode(read, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.NotNull(rope.Brand);
        json["brandId"] = rope.Brand.BrandId;
        return json.Deserialize<RopeValues>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }

    [Fact]
    public async Task Http_strict_binding_media_limits_queries_and_safe_errors()
    {
        await using var host = await HttpHost.Start();
        var c = host.Client;
        var metadata = await c.GetFromJsonAsync<ApiMetadataResponse>("/api/v1/metadata");
        Assert.NotNull(metadata);
        await Problem(await Json(c, "/ropes/query", "{\"unknown\":1}"), 400, "invalid_request");
        await Problem(await Json(c, "/ropes/query", "{\"take\":\"5\"}"), 400, "invalid_request");
        await Problem(await Json(c, "/ropes/query", "{\"Take\":5}"), 400, "invalid_request");
        await Problem(await Json(c, "/ropes/query", "{\"take\":1,\"take\":2}"), 400, "invalid_request");
        await Problem(await Json(c, "/ropes/query", "null"), 400, "invalid_request");
        await Problem(await Json(c, "/ropes/submissions", "{}"), 400, "invalid_request");
        await Problem(await Json(c, "/moderation/query", "{\"credentials\":null}"), 400, "invalid_request");
        await Problem(await Json(c, "/ropes/query", "{\"selection\":{\"categories\":[0]}}"), 400, "invalid_request");
        await Problem(await Json(c, "/ropes/query", "{\"take\":201}"), 400, "invalid_request");
        await Problem(await Json(c, "/ropes/query", new string(' ', V1Endpoints.MaximumBodyBytes + 1)), 413, "body_too_large");
        await Problem(await c.PostAsync("/api/v1/ropes/query", new StringContent("{}")), 415, "unsupported_media_type");
        await Problem(await c.GetAsync("/api/v1/ropes/1?includeUnverified=bad"), 400, "invalid_request");
        await Problem(await c.GetAsync("/api/v1/metadata?password=synthetic"), 400, "invalid_request");
        await Problem(await c.GetAsync("/api/v1/unknown"), 404, "not_found");
        // Missing DI simulates an unexpected server fault; no exception/configuration is disclosed.
        var error = await Problem(await c.GetAsync("/api/v1/brands"), 500, "internal_error");
        Assert.DoesNotContain("IBrandService", error.Detail);
    }

    public class CancelledReadProxy : System.Reflection.DispatchProxy
    {
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        protected override object? Invoke(System.Reflection.MethodInfo? method, object?[]? args)
        {
            if (method!.Name != nameof(IRopeService.GetRopesPageAsync)) throw new NotSupportedException();
            return Read((CancellationToken)args![2]!);
        }
        private async Task<RopePageDto> Read(CancellationToken token)
        {
            Started.TrySetResult();
            try { await Task.Delay(Timeout.Infinite, token); }
            catch (OperationCanceledException) { Cancelled.TrySetResult(); throw; }
            throw new InvalidOperationException();
        }
    }

    private sealed class ChunkedJsonContent(string body) : HttpContent
    {
        protected override bool TryComputeLength(out long length) { length = 0; return false; }
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync(Encoding.UTF8.GetBytes(body)).AsTask();
    }

    [Fact]
    public async Task Http_chunked_body_limit_and_aborted_request_cancel_backend_read()
    {
        var service = System.Reflection.DispatchProxy.Create<IRopeService, CancelledReadProxy>();
        var proxy = (CancelledReadProxy)service;
        await using var host = await HttpHost.Start(service: service);
        var content = new ChunkedJsonContent(new string(' ', V1Endpoints.MaximumBodyBytes + 1));
        content.Headers.ContentType = new("application/json");
        await Problem(await host.Client.PostAsync("/api/v1/ropes/query", content), 413, "body_too_large");
        using var cancel = new CancellationTokenSource();
        var request = host.Client.PostAsJsonAsync("/api/v1/ropes/query", new RopePageRequest(), cancel.Token);
        await proxy.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
        await proxy.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task Http_openapi_matches_registered_routes_and_strict_schemas()
    {
        await using var host = await HttpHost.Start();
        var response = await host.Client.GetAsync("/api/v1/openapi.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var root = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("3.1.0", root.GetProperty("openapi").GetString());
        Assert.Equal(14, root.GetProperty("paths").EnumerateObject().Sum(p => p.Value.EnumerateObject().Count()));
        var schemas = root.GetProperty("components").GetProperty("schemas");
        Assert.False(schemas.GetProperty("RopeValues").GetProperty("additionalProperties").GetBoolean());
        Assert.DoesNotContain("RopeDto", schemas.EnumerateObject().Select(p => p.Name));
        Assert.Equal("integer", schemas.GetProperty("BrandResponse").GetProperty("properties").GetProperty("id").GetProperty("type").GetString());
        Assert.Equal(5, schemas.GetProperty("ApiCategory").GetProperty("enum").GetArrayLength());
        var snapshot = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "openapi.v1.snapshot.json"));
        Assert.True(System.Text.Json.Nodes.JsonNode.DeepEquals(System.Text.Json.Nodes.JsonNode.Parse(snapshot), System.Text.Json.Nodes.JsonNode.Parse(root.GetRawText())), "Regenerate api/v1/openapi.json from the current local host.");
        var required = schemas.GetProperty("CreateRopeSubmissionRequest").GetProperty("required").EnumerateArray().Select(x => x.GetString());
        Assert.Contains("values", required);
    }

    [SqlServerFact]
    public async Task Http_complete_series_and_options_never_return_partial_over_limit()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 5000);
        await using var host = await HttpHost.Start(f);
        await Problem(await Json(host.Client, "/ropes/series", "{\"selection\":{\"includeUnverified\":true}}"), 422, "read_limit_exceeded");
        await Problem(await host.Client.GetAsync("/api/v1/ropes/options?includeUnverified=true"), 422, "read_limit_exceeded");
    }

    [SqlServerFact]
    public async Task Http_moderation_child_budget_fails_before_materialization()
    {
        using var f = new SqlFixture();
        using (var db = f.CreateDbContext())
        {
            db.RopeEditSuggestions.AddRange(Enumerable.Range(0, 5000).Select(_ => new RopeEditSuggestion { RopeId = f.RopeId, RopeProperty = RopeProperty.Diameter, Diameter = 11 }));
            db.SaveChanges();
        }
        await using var host = await HttpHost.Start(f);
        f.ReadAudit.Enabled = true;
        await Problem(await host.Client.PostAsJsonAsync("/api/v1/moderation/query", new { credentials = Credentials(TestFixture.EditPassword) }), 422, "read_limit_exceeded");
        Assert.DoesNotContain(f.ReadAudit.Sql, sql => sql.Contains("[s].[Diameter]"));
        Assert.Equal(0, f.ReadAudit.SyncReads);
        Assert.Equal(0, f.ReadAudit.TrackedCount);
    }

    [SqlServerFact]
    public async Task Http_publication_paging_options_and_async_reads()
    {
        using var f = new SqlFixture();
        SeedReadRows(f, 8);
        await using var host = await HttpHost.Start(f);
        f.ReadAudit.Enabled = true;
        var c = host.Client;
        var pageResponse = await Json(c, "/ropes/query", "{\"take\":2}");
        var page = (await pageResponse.Content.ReadFromJsonAsync<RopePageResponse>())!;
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(2, page.Items.Count);
        Assert.All(page.Items, r => Assert.True(r.Verified));
        var options = (await c.GetFromJsonAsync<RopeOptionResponse[]>("/api/v1/ropes/options"))!;
        Assert.Equal(5, options.Length);
        var hiddenId = (await f.Data.GetRopes_VerifiedAsync(false))[0].RopeId;
        await Problem(await c.GetAsync($"/api/v1/ropes/{hiddenId}"), 404, "not_found");
        var hidden = await c.GetFromJsonAsync<RopeResponse>($"/api/v1/ropes/{hiddenId}?includeUnverified=true");
        Assert.False(hidden!.Verified);
        var selected = await Json(c, "/ropes/series", $"{{\"selection\":{{\"ropeIds\":[{hiddenId}]}}}}");
        Assert.Empty((await selected.Content.ReadFromJsonAsync<RopeSeriesResponse>())!.Items);
        Assert.Equal(0, f.ReadAudit.SyncReads);
        Assert.Equal(0, f.ReadAudit.TrackedCount);
        Assert.True(f.ReadAudit.AsyncReads > 0);
    }

    [SqlServerFact]
    public async Task Http_waiting_edits_are_listed_for_published_ropes()
    {
        using var f = new SqlFixture();
        await using var host = await HttpHost.Start(f);
        var c = host.Client;
        var path = $"/api/v1/ropes/{f.RopeId}/submissions";
        using (var db = f.CreateDbContext())
        {
            db.Ropes.Single(r => r.RopeId == f.RopeId).Verified = false;
            db.SaveChanges();
        }
        await Problem(await c.GetAsync(path), 404, "not_found");
        using (var db = f.CreateDbContext())
        {
            db.Ropes.Single(r => r.RopeId == f.RopeId).Verified = true;
            db.SaveChanges();
        }
        var legacy = Assert.Single((await c.GetFromJsonAsync<SubmissionResponse[]>(path))!);
        Assert.Equal(f.SuggestionId, legacy.Id);
        var current = await f.Data.GetRopeByIdAsync(f.RopeId);
        var request = new EditRopeSubmissionRequest { ExpectedVersion = VersionToken.Encode(current.RowVersion), Values = Values(current) with { DiameterMm = 11, SheathPercentage = null } };
        Assert.Equal(HttpStatusCode.Accepted, (await c.PostAsJsonAsync(path, request)).StatusCode);
        var waiting = (await c.GetFromJsonAsync<SubmissionResponse[]>(path))!;
        Assert.Equal(2, waiting.Length);
        Assert.Equal(new[] { "diameterMm", "sheathPercentage" }, waiting[1].Changes.Select(x => x.Field).Order());
        var diameter = waiting[1].Changes.Single(x => x.Field == "diameterMm");
        Assert.Equal(current.Diameter, diameter.Current.GetDouble());
        Assert.Equal(11, diameter.Proposed.GetDouble());
        Assert.Equal(JsonValueKind.Null, waiting[1].Changes.Single(x => x.Field == "sheathPercentage").Proposed.ValueKind);
        await Problem(await c.GetAsync("/api/v1/ropes/9999/submissions"), 404, "not_found");
    }

    [SqlServerFact]
    public async Task Http_create_edit_validation_stale_and_server_owned_fields()
    {
        using var f = new SqlFixture();
        await using var host = await HttpHost.Start(f);
        var c = host.Client;
        var current = await f.Data.GetRopeByIdAsync(f.RopeId);
        var values = Values(current);
        var noOp = await c.PostAsJsonAsync($"/api/v1/ropes/{f.RopeId}/submissions", new EditRopeSubmissionRequest { ExpectedVersion = VersionToken.Encode(current.RowVersion), Values = values });
        Assert.Equal(HttpStatusCode.Accepted, noOp.StatusCode);
        Assert.False((await noOp.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>())!.Changed);
        var changed = values with { DiameterMm = 11, SheathPercentage = null };
        var edit = await c.PostAsJsonAsync($"/api/v1/ropes/{f.RopeId}/submissions", new EditRopeSubmissionRequest { ExpectedVersion = VersionToken.Encode(current.RowVersion), Values = changed });
        Assert.Equal(HttpStatusCode.Accepted, edit.StatusCode);
        Assert.True((await edit.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>())!.Changed);
        await Problem(await c.PostAsJsonAsync($"/api/v1/ropes/{f.RopeId}/submissions", new EditRopeSubmissionRequest { ExpectedVersion = VersionToken.Encode(new byte[8]), Values = values }), 409, "stale_version");
        await Problem(await c.PostAsJsonAsync("/api/v1/ropes/submissions", new CreateRopeSubmissionRequest { Values = values with { Name = "New invalid brand", BrandId = 9999 } }), 400, "invalid_request");
        await Problem(await c.PostAsJsonAsync("/api/v1/ropes/submissions", new CreateRopeSubmissionRequest { Values = values with { Name = "New invalid diameter", DiameterMm = 0 } }), 400, "validation_failed");
        var body = JsonSerializer.SerializeToNode(new CreateRopeSubmissionRequest { Values = values })!;
        body["verified"] = true;
        await Problem(await Json(c, "/ropes/submissions", body.ToJsonString()), 400, "invalid_request");
        var create = await c.PostAsJsonAsync("/api/v1/ropes/submissions", new CreateRopeSubmissionRequest { Values = values with { Name = "New HTTP rope" } });
        Assert.Equal(HttpStatusCode.Accepted, create.StatusCode);
        using var db = f.CreateDbContext();
        Assert.False(db.Ropes.Single(r => r.Name == "New HTTP rope").Verified);
        Assert.Equal(10, db.Ropes.Single(r => r.RopeId == f.RopeId).Diameter);
        Assert.Equal(2, db.RopeEditSuggestions.Count(s => s.SubmissionId != null));
    }

    [SqlServerFact]
    public async Task Http_moderation_authorization_atomic_approval_stale_and_missing()
    {
        using var f = new SqlFixture();
        await using var host = await HttpHost.Start(f);
        var c = host.Client;
        foreach (var password in new[] { "", "synthetic-wrong", TestFixture.VerifyPassword, TestFixture.DeletePassword })
            await Problem(await c.PostAsJsonAsync("/api/v1/moderation/query", new { credentials = Credentials(password) }), 403, "forbidden");
        foreach (var action in new[] { "approve", "reject" })
            await Problem(await c.PostAsJsonAsync($"/api/v1/moderation/submissions/{f.SuggestionId}/{action}", action == "approve" ? (object)new { expectedVersion = VersionToken.Encode(f.Version), credentials = Credentials(TestFixture.VerifyPassword) } : new { credentials = Credentials(TestFixture.VerifyPassword) }), 403, "forbidden");
        await Problem(await c.PostAsJsonAsync($"/api/v1/moderation/ropes/{f.RopeId}/verify", new { expectedVersion = VersionToken.Encode(f.Version), credentials = Credentials(TestFixture.EditPassword) }), 403, "forbidden");
        await Problem(await c.PostAsJsonAsync($"/api/v1/moderation/ropes/{f.RopeId}/delete", new { expectedVersion = VersionToken.Encode(f.Version), credentials = Credentials(TestFixture.EditPassword) }), 403, "forbidden");
        f.AssertUnchanged();
        var groupId = await SubmitHalfCategoryAsync(f);
        var query = await c.PostAsJsonAsync("/api/v1/moderation/query", new { credentials = Credentials(TestFixture.EditPassword), take = 1 });
        var page = (await query.Content.ReadFromJsonAsync<ModerationPageResponse>())!;
        Assert.Single(page.Items);
        Assert.Equal(2, page.Items[0].Submissions.Count);
        Assert.Equal(7, page.Items[0].Submissions.Single(s => s.Id == groupId).Changes.Count);
        await Problem(await c.PostAsJsonAsync($"/api/v1/moderation/submissions/{groupId}/approve", new { expectedVersion = VersionToken.Encode(new byte[8]), credentials = Credentials(TestFixture.EditPassword) }), 409, "stale_version");
        var approval = await c.PostAsJsonAsync($"/api/v1/moderation/submissions/{groupId}/approve", new { expectedVersion = VersionToken.Encode(f.Version), credentials = Credentials(TestFixture.EditPassword) });
        Assert.Equal(HttpStatusCode.NoContent, approval.StatusCode);
        using (var db = f.CreateDbContext())
        {
            Assert.Equal(Category.Half, db.Ropes.Single().Category);
            Assert.Single(db.RopeEditSuggestions);
        }
        await Problem(await c.PostAsJsonAsync($"/api/v1/moderation/submissions/{groupId}/approve", new { expectedVersion = VersionToken.Encode(f.Version), credentials = Credentials(TestFixture.EditPassword) }), 404, "not_found");
        var reject = await c.PostAsJsonAsync($"/api/v1/moderation/submissions/{f.SuggestionId}/reject", new { credentials = Credentials(TestFixture.EditPassword) });
        Assert.Equal(HttpStatusCode.NoContent, reject.StatusCode);
    }

    [SqlServerFact]
    public async Task Http_verify_delete_versions_and_group_rejection()
    {
        using var f = new SqlFixture();
        await using var host = await HttpHost.Start(f);
        var c = host.Client;
        var groupId = await SubmitHalfCategoryAsync(f);
        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsJsonAsync($"/api/v1/moderation/submissions/{groupId}/reject", new { credentials = Credentials(TestFixture.EditPassword) })).StatusCode);
        f.AssertUnchanged();
        var old = VersionToken.Encode(f.Version);
        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsJsonAsync($"/api/v1/moderation/ropes/{f.RopeId}/verify", new { expectedVersion = old, credentials = Credentials(TestFixture.VerifyPassword) })).StatusCode);
        await Problem(await c.PostAsJsonAsync($"/api/v1/moderation/ropes/{f.RopeId}/delete", new { expectedVersion = old, credentials = Credentials(TestFixture.DeletePassword) }), 409, "stale_version");
        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsJsonAsync($"/api/v1/moderation/ropes/{f.RopeId}/delete", new { expectedVersion = VersionToken.Encode(f.Version), credentials = Credentials(TestFixture.DeletePassword) })).StatusCode);
        await Problem(await c.GetAsync($"/api/v1/ropes/{f.RopeId}"), 404, "not_found");
    }
}
