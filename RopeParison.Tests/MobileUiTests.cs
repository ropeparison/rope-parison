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
        Directory.CreateDirectory(Path.Combine(root, "m"));
        await File.WriteAllTextAsync(Path.Combine(root, "m", "index.html"), "mobile page");
        await File.WriteAllTextAsync(Path.Combine(root, "m", "main-ABC123.js"), new string('/', 5000));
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
    [InlineData("/m")]
    [InlineData("/m/")]
    [InlineData("/m/ropes/1035")]
    [InlineData("/m/compare?ropes=1192,1193")]
    public async Task Angular_addresses_return_the_mobile_page_uncached(string path)
    {
        var response = await client.GetAsync(path);
        Assert.Equal("mobile page", await response.Content.ReadAsStringAsync());
        Assert.Equal("text/html", response.Content.Headers.ContentType!.MediaType);
        Assert.True(response.Headers.CacheControl!.NoCache);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/ropes")]
    [InlineData("/missing")]
    public async Task Other_addresses_still_reach_Blazor(string path) =>
        Assert.Equal("blazor page", await client.GetStringAsync(path));

    [Fact]
    public async Task Hashed_files_are_compressed_and_cached_and_missing_files_are_not_found()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/m/main-ABC123.js");
        request.Headers.AcceptEncoding.ParseAdd("br");
        var response = await client.SendAsync(request);
        Assert.Equal("br", response.Content.Headers.ContentEncoding.Single());
        Assert.Equal(TimeSpan.FromDays(365), response.Headers.CacheControl!.MaxAge);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/m/main-OLD.js")).StatusCode);
    }
}
