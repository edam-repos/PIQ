using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Security;

/// <summary>
/// Boots the API with exactly one allowed client origin, the way the Development host is configured (<c>DEC-062</c>),
/// so the policy can be exercised without depending on which appsettings file a test run happens to load.
/// </summary>
public sealed class ClientOriginWebApplicationFactory : PiqWebApplicationFactory
{
    /// <summary>The origin the client is served from in development.</summary>
    public const string ClientOrigin = "http://localhost:5002";

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        base.ConfigureWebHost(builder);

        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["PIQ:Cors:AllowedOrigins:0"] = ClientOrigin,
            }));
    }
}

/// <summary>
/// Proves the wave's cross-origin decision against the host the API actually boots: the browser's preflight is answered
/// by the policy and not by the gateway checkpoint, the origin it names is echoed, an unnamed origin is not, and a real
/// read carries the same allowance. Without this, the shell would be a client that compiles and cannot call anything.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ClientCorsTests : IClassFixture<ClientOriginWebApplicationFactory>
{
    private readonly ClientOriginWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host configured with the client's development origin.</param>
    public ClientCorsTests(ClientOriginWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheBrowserPreflightIsAnsweredByThePolicyWithTheConfiguredOrigin()
    {
        using var client = _factory.CreateClient();
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/opportunities");

        preflight.Headers.Add("Origin", ClientOriginWebApplicationFactory.ClientOrigin);
        preflight.Headers.Add("Access-Control-Request-Method", "GET");
        preflight.Headers.Add("Access-Control-Request-Headers", "authorization,x-piq-application-token");

        var response = await client.SendAsync(preflight);

        // A preflight carries no credential by design, so a 401 here would mean the gateway checkpoint answered a
        // request the browser could never have authenticated.
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(
            ClientOriginWebApplicationFactory.ClientOrigin,
            Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task AnOriginNobodyConfiguredIsNotEchoedBack()
    {
        using var client = _factory.CreateClient();
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/opportunities");

        preflight.Headers.Add("Origin", "http://attacker.example");
        preflight.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(preflight);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task ARealReadFromTheConfiguredOriginCarriesTheAllowanceAndTheRecordedPage()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.AnalystUserName,
                PiqWebApplicationFactory.AnalystPassword);

            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/opportunities?symbol={symbol}&skip=0&take=10");
            request.Headers.Add("Origin", ClientOriginWebApplicationFactory.ClientOrigin);

            var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(
                ClientOriginWebApplicationFactory.ClientOrigin,
                Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));

            // The shape the client binds: a page with items and a total, not an array.
            var page = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
            Assert.Equal(symbol, page.GetProperty("items")[0].GetProperty("symbol").GetString());
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheApplicationTokenCheckpointStillRefusesARequestThatCarriesNoCredential()
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/opportunities");
        request.Headers.Add("Origin", ClientOriginWebApplicationFactory.ClientOrigin);

        var response = await client.SendAsync(request);

        // CORS is a boundary, not an exemption: an allowed origin still has to present the platform's credential.
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(
            ClientOriginWebApplicationFactory.ClientOrigin,
            Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }
}
