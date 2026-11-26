using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.Security;

/// <summary>
/// End-to-end verification of the WI-0004 acceptance criteria: secured endpoints enforce capability
/// claims and return HTTP 401 / 403 appropriately, with application token validation running ahead of
/// authentication (PIQ 06, §3.1-§3.3).
/// </summary>
/// <summary>Requires the compose group (docker compose up -d); excluded by --filter Category!=Integration.</summary>
[Trait("Category", "Integration")]
public sealed class SecurityPipelineTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    public SecurityPipelineTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task Health_IsAnonymous_AndReturnsOk()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Opportunities_WithoutApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/opportunities");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Opportunities_WithApplicationTokenButNoBearerToken_Returns401()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetUserTokenAsync(client, PiqWebApplicationFactory.AnalystUserName, PiqWebApplicationFactory.AnalystPassword);

        // The bearer credential is deliberately not attached: application token validation passes,
        // authentication does not.
        var response = await client.GetAsync("/api/opportunities");

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Opportunities_WithGrantedCapability_Returns200()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetUserTokenAsync(client, PiqWebApplicationFactory.AnalystUserName, PiqWebApplicationFactory.AnalystPassword);
        AttachBearer(client, token);

        var response = await client.GetAsync("/api/opportunities");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Opportunities_WithTamperedBearerToken_Returns401()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetUserTokenAsync(client, PiqWebApplicationFactory.AnalystUserName, PiqWebApplicationFactory.AnalystPassword);
        AttachBearer(client, token[..^3] + "abc");

        var response = await client.GetAsync("/api/opportunities");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpdateThesis_WithoutThesisModifyCapability_Returns403()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetUserTokenAsync(client, PiqWebApplicationFactory.AnalystUserName, PiqWebApplicationFactory.AnalystPassword);
        AttachBearer(client, token);

        var response = await client.PostAsJsonAsync("/api/thesis", new
        {
            opportunityId = Guid.NewGuid(),
            thesisStatement = "Enterprise AI adoption sustains accelerated computing demand.",
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateThesis_WithThesisModifyCapability_PassesAuthorization()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetUserTokenAsync(client, PiqWebApplicationFactory.PortfolioManagerUserName, PiqWebApplicationFactory.PortfolioManagerPassword);
        AttachBearer(client, token);

        var response = await client.PostAsJsonAsync("/api/thesis", new
        {
            opportunityId = Guid.NewGuid(),
            thesisStatement = "Enterprise AI adoption sustains accelerated computing demand.",
            confidenceScore = 70,
            predictabilityScore = 60,
            assumptions = Array.Empty<object>(),
            risks = Array.Empty<object>(),
            catalysts = Array.Empty<object>(),
        });

        // 404 proves the request cleared application token validation and the Thesis.Modify policy: the engine
        // is reachable and refused the submission only because the opportunity does not exist (WAVE-1.3).
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetThesis_WithThesisReadCapability_Returns404WhenNoThesisExists()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetUserTokenAsync(client, PiqWebApplicationFactory.AnalystUserName, PiqWebApplicationFactory.AnalystPassword);
        AttachBearer(client, token);

        var response = await client.GetAsync($"/api/thesis/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ExecuteAgent_WithoutAgentExecuteCapability_Returns403()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetUserTokenAsync(client, PiqWebApplicationFactory.AnalystUserName, PiqWebApplicationFactory.AnalystPassword);
        AttachBearer(client, token);

        var response = await client.PostAsJsonAsync("/api/agents/execute", new
        {
            agentRole = "RiskAnalyst",
            objective = "Assess position risk.",
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ExecuteAgent_WithAgentExecuteCapability_PassesAuthorization()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetUserTokenAsync(client, PiqWebApplicationFactory.PortfolioManagerUserName, PiqWebApplicationFactory.PortfolioManagerPassword);
        AttachBearer(client, token);

        var response = await client.PostAsJsonAsync("/api/agents/execute", new
        {
            agentRole = "RiskAnalyst",
            objective = "Assess position risk.",
        });

        Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);

        // WI-0121: the route tells the truth about why it is 501. The role contracts (WI-0031) and the guardrail
        // (WI-0032) landed in WAVE-1.5; what is missing is the hosted loop (WI-0092), durable turns (WI-0095) and the
        // rate budget (WI-0091).
        using var problem = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var detail = problem.RootElement.GetProperty("detail").GetString() ?? string.Empty;

        Assert.Contains("WI-0092", detail, StringComparison.Ordinal);
        Assert.Contains("WI-0095", detail, StringComparison.Ordinal);
        Assert.Contains("WI-0091", detail, StringComparison.Ordinal);
        Assert.DoesNotContain("WI-0031", detail, StringComparison.Ordinal);
        Assert.DoesNotContain("WI-0032", detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SecurityMe_ReturnsPrincipalTenantAndCapabilities()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetUserTokenAsync(client, PiqWebApplicationFactory.AnalystUserName, PiqWebApplicationFactory.AnalystPassword);
        AttachBearer(client, token);

        var response = await client.GetAsync("/api/security/me");
        response.EnsureSuccessStatusCode();

        var principal = await response.Content.ReadFromJsonAsync<SecurityEndpoints.PrincipalResponse>();

        Assert.NotNull(principal);
        Assert.Equal(PiqWebApplicationFactory.AnalystDisplayName, principal!.Name);
        Assert.Equal("User", principal.PrincipalType);
        Assert.Equal("piq-integration", principal.TenantId);
        Assert.Contains("Opportunity.Read", principal.Capabilities);
        Assert.DoesNotContain("Administration.Manage", principal.Capabilities);
    }

    [Fact]
    public async Task SecurityMe_WithAgentToken_ReturnsAgentPrincipal()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetAgentTokenAsync(client, "RiskAnalyst");
        AttachBearer(client, token);

        var response = await client.GetAsync("/api/security/me");
        response.EnsureSuccessStatusCode();

        var principal = await response.Content.ReadFromJsonAsync<SecurityEndpoints.PrincipalResponse>();

        Assert.NotNull(principal);
        Assert.Equal("Agent", principal!.PrincipalType);
        Assert.Equal("RiskAnalyst", principal.AgentRole);
        Assert.Contains("Risk.Execute", principal.Capabilities);
        Assert.DoesNotContain("Administration.Manage", principal.Capabilities);
    }

    [Fact]
    public async Task DevelopmentToken_WithoutApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/security/development-token", new
        {
            userName = PiqWebApplicationFactory.AnalystUserName,
            password = PiqWebApplicationFactory.AnalystPassword,
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DevelopmentToken_WithInvalidCredentials_Returns401()
    {
        using var client = CreateClientWithApplicationToken();

        var response = await client.PostAsJsonAsync("/api/security/development-token", new
        {
            userName = PiqWebApplicationFactory.AnalystUserName,
            password = "wrong-password",
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private HttpClient CreateClientWithApplicationToken()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            PiqSecurityHeaders.ApplicationToken,
            PiqWebApplicationFactory.ApplicationToken);

        return client;
    }

    private static void AttachBearer(HttpClient client, string token) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    private static async Task<string> GetUserTokenAsync(HttpClient client, string userName, string password)
    {
        var response = await client.PostAsJsonAsync("/api/security/development-token", new { userName, password });
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<SecurityEndpoints.DevelopmentTokenResponse>();
        Assert.NotNull(payload);

        return payload!.AccessToken;
    }

    private static async Task<string> GetAgentTokenAsync(HttpClient client, string agentRole)
    {
        var response = await client.PostAsJsonAsync("/api/security/development-token", new { agentRole });
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<SecurityEndpoints.DevelopmentTokenResponse>();
        Assert.NotNull(payload);

        return payload!.AccessToken;
    }
}
