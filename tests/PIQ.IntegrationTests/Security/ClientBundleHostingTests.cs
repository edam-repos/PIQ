using System.Net;
using Microsoft.AspNetCore.Hosting;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Security;

/// <summary>
/// Boots the API the way the container image is laid out: an application directory that carries a Blazor WebAssembly
/// bundle under <c>wwwroot</c> (`WAVE-3.3-Refinement`, `DEC-124`).
/// </summary>
public sealed class ClientBundleWebApplicationFactory : PiqWebApplicationFactory
{
    /// <summary>Marker the fixture shell carries, so a test can tell the bundle from an API problem document.</summary>
    public const string ShellMarker = "PIQ client fixture";

    /// <summary>The temporary web root that stands in for the image's <c>wwwroot</c>.</summary>
    public string WebRoot { get; } = Path.Combine(Path.GetTempPath(), "piq-client-fixture-" + Guid.NewGuid().ToString("N"));

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        base.ConfigureWebHost(builder);

        // The image stages the client publish under wwwroot; the test stands a minimal shell in the same place rather
        // than depending on a publish that the suite does not own. The `.dat` file reproduces the extension the
        // framework's content-type provider does not know, which is the file the WebAssembly runtime loads its ICU
        // data from (WAVE-3.6).
        Directory.CreateDirectory(WebRoot);
        File.WriteAllText(
            Path.Combine(WebRoot, "index.html"),
            $"<!DOCTYPE html><html lang=\"en\"><head><base href=\"/\" /><title>PIQ</title></head>" +
            $"<body><div id=\"app\">{ShellMarker}</div></body></html>");

        var framework = Path.Combine(WebRoot, "_framework");
        Directory.CreateDirectory(framework);
        File.WriteAllText(Path.Combine(framework, "icudt_fixture.dat"), "fixture-icu-data");

        builder.UseWebRoot(WebRoot);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && Directory.Exists(WebRoot))
        {
            Directory.Delete(WebRoot, recursive: true);
        }
    }
}

/// <summary>
/// Proves the refinement's hosting contract: the API serves the bundle from its own origin when one is present, a
/// navigation path answers the shell, the static assets need no platform credential, an unmatched path under
/// <c>/api</c> stays a JSON 404, and a host without a bundle answers a named absence instead of an empty page
/// (`DEC-124`, `DEC-090`, `DEC-094`).
/// </summary>
[Trait("Category", "Integration")]
public sealed class ClientBundleHostingTests : IClassFixture<ClientBundleWebApplicationFactory>
{
    private const string ProblemJson = "application/problem+json";

    private readonly ClientBundleWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with a bundle present in its web root.</param>
    public ClientBundleHostingTests(ClientBundleWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheRootServesTheShellWithoutAPlatformCredential()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/");

        // Static files are served before the application-token checkpoint (DEC-062's preflight precedent): an asset
        // download carries no platform credential, and a 401 here would mean the shell could never load.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains(ClientBundleWebApplicationFactory.ShellMarker, await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ADeepLinkAnswersTheShellBecauseTheSpaFallbackOwnsIt()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync($"/dashboard/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(ClientBundleWebApplicationFactory.ShellMarker, await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnUnknownApiPathIsAJson404AndNeverTheShell()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/does-not-exist");

        // A caller that mistypes a route must not receive HTML it would try to parse as JSON.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("No API route matches this path", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AFrameworkDataFileIsServedWithoutAPlatformCredential()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/_framework/icudt_fixture.dat");

        // The WebAssembly runtime asks for its ICU data with an extension the framework's provider does not know.
        // Skipping that file is how a served client failed to boot: the request fell through to the gateway and was
        // answered 401 (WAVE-3.6). Every file in the bundle is served; an unknown type travels as octet-stream.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/octet-stream", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("fixture-icu-data", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AMissingAssetIsA404AndNotAnAuthenticationFailure()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/missing.js");

        // A stale or mistyped asset URL is a missing file. It must not be reported as a missing credential
        // (WI-0168): that turned every broken asset reference into a sign-in looking failure.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("No static file matches this path", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheApplicationTokenCheckpointStillRefusesAnApiReadWithoutACredential()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/opportunities");

        // Serving a browser does not exempt the API: the checkpoint precedes identity and business functions.
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

/// <summary>
/// Proves the other half of the contract: a host with no bundle says so, at the first navigation, with a problem
/// document that names the remedy — never an empty 200 and never a silent HTML fallback over the API.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ClientBundleAbsenceTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with no web root, the way a development API runs.</param>
    public ClientBundleAbsenceTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ANavigationPathIsANamedAbsenceWhenNoBundleIsHosted()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/dashboard/" + Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains(
            "The client bundle is not hosted here",
            await response.Content.ReadAsStringAsync(),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheApiKeepsAnsweringWhenNoBundleIsHosted()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        // The absence of a client changes no API fact, and the diagnostics route stays anonymous.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
