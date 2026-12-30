using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.DependencyInjection;

namespace RopeParison.Api;

// Serves the Angular UI as the default site. The Blazor site keeps every other address, starting at /ropes.
public static class MobileUi
{
    private const string Folder = "/app";
    private const string RopeData = "/api/v1/ropes/series";

    // Keep in step with RopeParison.Mobile/src/app/app.routes.ts.
    private static readonly string[] Pages = ["/", "/rope/{id}", "/rope/{id}/edit", "/add", "/compare", "/chart"];

    // Compression over HTTPS is safe here because only public files and public rope data use it.
    public static IServiceCollection AddMobileUi(this IServiceCollection services) =>
        services.AddResponseCompression(options => options.EnableForHttps = true);

    public static void UseMobileUiFiles(this WebApplication app)
    {
        // The Blazor table used to be the home page. Its shared comparisons always carry a version.
        app.Use((context, next) =>
        {
            if (context.Request.Path != "/" || !context.Request.Query.ContainsKey("v")) return next(context);
            context.Response.Redirect("/ropes" + context.Request.QueryString);
            return Task.CompletedTask;
        });
        app.UseWhen(c => c.Request.Path.StartsWithSegments(Folder) || c.Request.Path.StartsWithSegments(RopeData),
            branch => branch.UseResponseCompression());
        app.UseWhen(c => c.Request.Path.StartsWithSegments(Folder), branch => branch.UseStaticFiles(Files));
    }

    public static void MapMobileUi(this WebApplication app)
    {
        foreach (var page in Pages) app.MapFallbackToFile(page, "app/index.html", Files);
    }

    private static StaticFileOptions Files => new()
    {
        // Angular puts a content hash in script and style names. Other files must be checked each time.
        OnPrepareResponse = c => c.Context.Response.Headers.CacheControl =
            Path.GetExtension(c.File.Name) is ".js" or ".css" ? "public, max-age=31536000, immutable" : "no-cache"
    };
}
