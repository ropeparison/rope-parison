using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using RopeParison.Api;
using Xunit;

namespace RopeParison.Tests;

public sealed class MobileUiTests : IAsyncLifetime
{
    private readonly string root = Directory.CreateTempSubdirectory("ropeparison-mobile-").FullName;
    private WebApplication app = null!;
    private HttpClient client = null!;

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(Path.Combine(root, "app"));
        await File.WriteAllTextAsync(Path.Combine(root, "app", "index.html"), "mobile page");
        await File.WriteAllTextAsync(Path.Combine(root, "app", "main-ABC123.js"), new string('/', 5000));
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = root });
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddMobileUi();
        app = builder.Build();
        app.UseMobileUiFiles();
        app.UseStaticFiles();
        app.UseRouting();
        app.MapMobileUi();
        app.MapFallback("{*path:nonfile}", () => "blazor page");
        await app.StartAsync();
        client = new() { BaseAddress = new Uri(app.Urls.Single()) };
    }

    public async Task DisposeAsync()
    {
        client.Dispose();
        await app.DisposeAsync();
        Directory.Delete(root, true);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/?utm_source=example")]
    [InlineData("/rope/1035")]
    [InlineData("/rope/1035/edit")]
    [InlineData("/add")]
    [InlineData("/compare?ropes=1192,1193")]
    [InlineData("/chart")]
    public async Task Angular_addresses_return_the_mobile_page_uncached(string path)
    {
        var response = await client.GetAsync(path);
        Assert.Equal("mobile page", await response.Content.ReadAsStringAsync());
        Assert.Equal("text/html", response.Content.Headers.ContentType!.MediaType);
        Assert.True(response.Headers.CacheControl!.NoCache);
    }

    [Theory]
    [InlineData("/ropes")]
    [InlineData("/ropes?v=1&ropes=1192")]
    [InlineData("/scatter")]
    [InlineData("/editRope/1/1035")]
    [InlineData("/addRope")]
    [InlineData("/ropeHistory")]
    [InlineData("/verifyRope/1")]
    [InlineData("/missing")]
    public async Task Other_addresses_still_reach_Blazor(string path) =>
        Assert.Equal("blazor page", await client.GetStringAsync(path));

    // The Blazor table used to be the home page, so shared comparisons can have this address.
    [Fact]
    public async Task Old_shared_links_to_the_home_page_open_in_Blazor()
    {
        var response = await client.GetAsync("/?v=1&ropes=1192,1193&sort=name-desc");
        Assert.Equal("blazor page", await response.Content.ReadAsStringAsync());
        Assert.Equal("/ropes?v=1&ropes=1192,1193&sort=name-desc", response.RequestMessage!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task Hashed_files_are_compressed_and_cached_and_missing_files_are_not_found()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/app/main-ABC123.js");
        request.Headers.AcceptEncoding.ParseAdd("br");
        var response = await client.SendAsync(request);
        Assert.Equal("br", response.Content.Headers.ContentEncoding.Single());
        Assert.Equal(TimeSpan.FromDays(365), response.Headers.CacheControl!.MaxAge);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/app/main-OLD.js")).StatusCode);
    }
}
