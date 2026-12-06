using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;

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

    /// <summary>Title of the problem document served when a file-like path matches no static file.</summary>
    public const string NoStaticFileTitle = "No static file matches this path";

    /// <summary>Detail of the problem document served when a file-like path matches no static file.</summary>
    public const string NoStaticFileDetail =
        "The path names a file (it carries an extension) and no such file exists in this bundle. It is a 404 and " +
        "not an authentication failure: a stale or mistyped asset URL is a missing file, not a missing credential " +
        "(WAVE-3.6, WI-0168).";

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

        // Every file in the bundle is served, including extensions the framework's provider does not know. The
        // WebAssembly runtime asks for `_framework/icudt_*.dat`; an unknown type skipped by the middleware falls
        // through to the gateway and is refused as unauthenticated, which is how a served client failed to boot
        // (`WAVE-3.6`).
        app.UseStaticFiles(new StaticFileOptions
        {
            ContentTypeProvider = new BundleContentTypeProvider(),

            // WAVE-3.43 (WI-0224, found in the wild): the bundle's assets are unversioned — `css/app.css`, `js/piq-collapse.js`, the
            // framework's `dotnet.wasm` — so without a cache directive a browser applies heuristic caching and can keep the previous
            // build across a reload. A reader then reports "still not fixed" while the server is serving the fix. A development host
            // answers `no-cache, must-revalidate` and lets the ETag make each revalidation a 304.
            OnPrepareResponse = context =>
                context.Context.Response.Headers.CacheControl = "no-cache, must-revalidate",
        });

        return app;
    }

    /// <summary>
    /// Maps the SPA fallback: a navigation path the API does not own answers the bundle's <c>index.html</c>, a path
    /// under <c>/api</c> (or <c>/hangfire</c>) stays a JSON 404, and a file-like path with no file stays a **404**
    /// rather than reaching the application-token checkpoint. Map it after every API endpoint.
    /// </summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqClientFallback(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // The explicit `{*path}` pattern replaces the default `{*path:nonfile}`: a missing asset must be answered as
        // missing, not skipped and then refused as unauthenticated (WAVE-3.6, WI-0168).
        app.MapFallback("{*path}", async (HttpContext context, IWebHostEnvironment environment) =>
            {
                if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) ||
                    context.Request.Path.StartsWithSegments("/hangfire", StringComparison.OrdinalIgnoreCase))
                {
                    return Results.Problem(
                        title: NoApiRouteTitle,
                        detail: NoApiRouteDetail,
                        statusCode: StatusCodes.Status404NotFound);
                }

                if (Path.HasExtension(context.Request.Path.Value))
                {
                    return Results.Problem(
                        title: NoStaticFileTitle,
                        detail: NoStaticFileDetail,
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

    /// <summary>
    /// A content-type provider that serves <b>every</b> file in the bundle: a known extension keeps its real media
    /// type, and anything else is served as <c>application/octet-stream</c> instead of being skipped. Skipping was
    /// the boot failure: the ICU data file (<c>.dat</c>) has no registered type, so the static-file middleware passed
    /// the request on and the gateway answered 401 (`WAVE-3.6`).
    /// </summary>
    private sealed class BundleContentTypeProvider : IContentTypeProvider
    {
        private static readonly FileExtensionContentTypeProvider Known = new();

        /// <inheritdoc />
        public bool TryGetContentType(string subpath, out string contentType)
        {
            if (Known.TryGetContentType(subpath, out var known))
            {
                contentType = known;
                return true;
            }

            contentType = "application/octet-stream";
            return true;
        }
    }
}
