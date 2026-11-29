using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves the onboarding route's refusals against the real host (<c>WAVE-3.19</c>, <c>DEC-144</c>): the application-token
/// checkpoint, the capability check, the shape check and the duplicate rule. The successful creation needs a market-data
/// provider, so it is proved against the running host rather than in this suite, which must not depend on a network call.
/// </summary>
[Trait("Category", "Integration")]
public sealed class OpportunityOnboardingRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public OpportunityOnboardingRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task Onboard_WithoutTheApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/opportunities", new { symbol = "AAPL" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Onboard_AsTheAnalyst_Returns403()
    {
        using var client = await CreateSignedInClientAsync(
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var response = await client.PostAsJsonAsync("/api/opportunities", new { symbol = "AAPL" });

        // The analyst holds Opportunity.Read, not Opportunity.Update.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Onboard_ABlankSymbol_Returns400()
    {
        using var client = await CreateSignedInClientAsync(
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var response = await client.PostAsJsonAsync("/api/opportunities", new { symbol = "   " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Onboard_A_symbolAlreadyTracked_Returns409WithItsIdentifier()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol, close: 123.45m);

            using var client = await CreateSignedInClientAsync(
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            var response = await client.PostAsJsonAsync("/api/opportunities", new { symbol });
            var body = await response.Content.ReadAsStringAsync();

            // The duplicate is refused before any provider call: the platform names the row it already holds.
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Contains(opportunityId.ToString(), body, StringComparison.Ordinal);
            Assert.Contains(symbol, body, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private async Task<HttpClient> CreateSignedInClientAsync(string userName, string password)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-PIQ-Application-Token", PiqWebApplicationFactory.ApplicationToken);

        var token = await GetTokenAsync(client, userName, password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    private static async Task<string> GetTokenAsync(HttpClient client, string userName, string password)
    {
        var response = await client.PostAsJsonAsync(
            "/api/security/development-token",
            new { userName, password });

        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<DevelopmentTokenBody>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body!.AccessToken));

        return body.AccessToken;
    }

    private sealed record DevelopmentTokenBody(string AccessToken);
}
