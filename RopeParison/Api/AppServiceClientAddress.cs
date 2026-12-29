using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;

namespace RopeParison.Api;

// App Service terminates each connection at its own proxy and appends the visitor's address to X-Forwarded-For.
// Without this, every visitor has the proxy's address and shares one API budget.
public static class AppServiceClientAddress
{
    // App Service sets WEBSITE_SITE_NAME. Elsewhere callers connect directly, so their headers are never trusted.
    // The platform's own switch already does this. Running twice would accept an address supplied by the caller.
    internal static bool IsNeeded(IConfiguration configuration) =>
        !string.IsNullOrEmpty(configuration["WEBSITE_SITE_NAME"])
        && !string.Equals(configuration["FORWARDEDHEADERS_ENABLED"], "true", StringComparison.OrdinalIgnoreCase);

    public static IApplicationBuilder UseAppServiceClientAddress(this IApplicationBuilder app, IConfiguration configuration)
    {
        if (!IsNeeded(configuration)) return app;
        // One hop: use only the last entry, which the proxy wrote. Earlier entries come from the caller.
        var options = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor, ForwardLimit = 1 };
        // The proxy has no fixed address to list. App Service only admits requests through it.
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        return app.UseForwardedHeaders(options);
    }
}
