using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.DependencyInjection;

namespace RopeParison.Api;

// Serves the Angular build in wwwroot/m at /m, next to the Blazor site.
public static class MobileUi
{
    private const string Root = "/m";
    private const string RopeData = "/api/v1/ropes/series";

    // Compression over HTTPS is safe here because only public files and public rope data use it.
    public static IServiceCollection AddMobileUi(this IServiceCollection services) =>
        services.AddResponseCompression(options => options.EnableForHttps = true);

    public static void UseMobileUiFiles(this WebApplication app)
    {
        app.UseWhen(c => c.Request.Path.StartsWithSegments(Root) || c.Request.Path.StartsWithSegments(RopeData),
            branch => branch.UseResponseCompression());
        app.UseWhen(c => c.Request.Path.StartsWithSegments(Root), branch => branch.UseStaticFiles(Files));
    }

    // Addresses such as /m/compare belong to the Angular router. Missing files still return 404.
    public static void MapMobileUi(this WebApplication app) =>
        app.MapFallbackToFile(Root + "/{**path:nonfile}", "m/index.html", Files);

    private static StaticFileOptions Files => new()
    {
        // Angular puts a content hash in script and style names. Other files must be checked each time.
        OnPrepareResponse = c => c.Context.Response.Headers.CacheControl =
            Path.GetExtension(c.File.Name) is ".js" or ".css" ? "public, max-age=31536000, immutable" : "no-cache"
    };
}
