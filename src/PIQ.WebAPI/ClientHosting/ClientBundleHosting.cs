using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace PIQ.WebAPI.ClientHosting;

/// <summary>
/// Serves the Blazor WebAssembly bundle from the API's own origin when the deployment carries it
/// (`WAVE-3.3-Refinement`, `DEC-124`). The client is a set of static files: hosting it beside the API removes the
/// second host and the cross-origin boundary for it, introduces no CDN (`DEC-083`) and changes no API route.
/// <para>
/// The absence is named rather than silent (`DEC-090`, `DEC-094`): an API deployed without a bundle answers a
/// problem document saying so, at startup and at the first navigation, instead of an empty 200 or an HTML fallback
/// over an API path.
/// </para>
/// </summary>
public static class ClientBundleHosting
{
    /// <summary>The SPA entry point the bundle must contain.</summary>
    public const string IndexFileName = "index.html";

    /// <summary>Title of the problem document served when no bundle is present.</summary>
    public const string NotHostedTitle = "The client bundle is not hosted here";

    /// <summary>Detail of the problem document served when no bundle is present.</summary>
    public const string NotHostedDetail =
        "This host serves the API only: no wwwroot/index.html was found beside the application. A deployment that " +
        "intends to serve the Blazor WebAssembly client publishes it into wwwroot (tools/Build-PiqImage.ps1 does " +
        "that for the container image). The API routes are unaffected and remain available under /api.";

    /// <summary>Detail of the problem document served for an unmatched API path.</summary>
    public const string NoApiRouteTitle = "No API route matches this path";

    /// <summary>Detail of the problem document served for an unmatched API path.</summary>
    public const string NoApiRouteDetail =
        "The path is under /api, which is answered as JSON. The client shell is never served here, so a mistyped " +
        "route fails as a 404 rather than as an HTML page a caller would try to parse as JSON.";

    /// <summary>
    /// Adds the static-file middleware, default documents included. Call this <b>before</b> the application-token
    /// checkpoint: an asset download carries no platform credential, exactly as a CORS preflight does not
    /// (`DEC-062`).
    /// </summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication UsePiqClientBundle(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseDefaultFiles();
        app.UseStaticFiles();

        return app;
    }

    /// <summary>
    /// Maps the SPA fallback: a navigation path the API does not own answers the bundle's <c>index.html</c>, while a
    /// path under <c>/api</c> (or <c>/hangfire</c>) stays a JSON 404. Map it after every API endpoint.
    /// </summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqClientFallback(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapFallback(async (HttpContext context, IWebHostEnvironment environment) =>
            {
                if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) ||
                    context.Request.Path.StartsWithSegments("/hangfire", StringComparison.OrdinalIgnoreCase))
                {
                    return Results.Problem(
                        title: NoApiRouteTitle,
                        detail: NoApiRouteDetail,
                        statusCode: StatusCodes.Status404NotFound);
                }

                var indexPath = IndexPath(environment);

                return indexPath is not null && File.Exists(indexPath)
                    ? Results.File(indexPath, "text/html")
                    : Results.Problem(
                        title: NotHostedTitle,
                        detail: NotHostedDetail,
                        statusCode: StatusCodes.Status404NotFound);
            })
            .AllowAnonymous();

        return app;
    }

    /// <summary>Resolves the bundle's <c>index.html</c>, or <c>null</c> when the host has no web root.</summary>
    /// <param name="environment">Host environment that carries the web root.</param>
    /// <returns>The full path, or <c>null</c>.</returns>
    public static string? IndexPath(IWebHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);

        return string.IsNullOrEmpty(environment.WebRootPath)
            ? null
            : Path.Combine(environment.WebRootPath, IndexFileName);
    }

    /// <summary>Counts the files under the web root, so startup can report a present or absent bundle.</summary>
    /// <param name="environment">Host environment that carries the web root.</param>
    /// <returns>The file count, or 0 when the host has no web root.</returns>
    public static int CountBundleFiles(IWebHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);

        return string.IsNullOrEmpty(environment.WebRootPath) || !Directory.Exists(environment.WebRootPath)
            ? 0
            : Directory.EnumerateFiles(environment.WebRootPath, "*", SearchOption.AllDirectories).Count();
    }
}
