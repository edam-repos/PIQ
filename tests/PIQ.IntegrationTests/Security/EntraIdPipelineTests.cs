using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PIQ.Domain.Security;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.Security;

/// <summary>
/// Proves the Microsoft Entra ID branch of the security pipeline without a real tenant: the scheme router sends
/// a non-local issuer to <c>PIQ.EntraId</c>, that scheme validates the signature, and capability authorization
/// applies the same rules the local development issuer gets. PIQ uses this mocked issuer for development and
/// testing; a real tenant is deferred (DEC-017).
/// </summary>
/// <summary>Requires the compose group (docker compose up -d); excluded by --filter Category!=Integration.</summary>
[Trait("Category", "Integration")]
public sealed class EntraIdPipelineTests : IClassFixture<MockEntraWebApplicationFactory>
{
    private const string ApplicationTokenHeader = "X-PIQ-Application-Token";

    private readonly MockEntraWebApplicationFactory _factory;

    public EntraIdPipelineTests(MockEntraWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task MockedEntraToken_WithCapability_IsAuthorized()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            ApplicationTokenHeader,
            PiqWebApplicationFactory.ApplicationToken);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            MockEntraWebApplicationFactory.CreateToken([PiqCapabilities.OpportunityRead]));

        var response = await client.GetAsync("/api/opportunities");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task MockedEntraToken_WithoutTheCapability_Returns403()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            ApplicationTokenHeader,
            PiqWebApplicationFactory.ApplicationToken);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            MockEntraWebApplicationFactory.CreateToken([PiqCapabilities.ThesisRead]));

        var response = await client.GetAsync("/api/opportunities");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task MockedEntraToken_WithAnInvalidSignature_Returns401()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(ApplicationTokenHeader, PiqWebApplicationFactory.ApplicationToken);

        var token = MockEntraWebApplicationFactory.CreateToken([PiqCapabilities.OpportunityRead]);
        // Flip the signature so the token parses but does not validate.
        var tampered = token[..^4] + (token.EndsWith("AAAA", StringComparison.Ordinal) ? "BBBB" : "AAAA");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tampered);

        var response = await client.GetAsync("/api/opportunities");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MockedEntraToken_ReachesThePrincipalEndpointWithItsCapabilities()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(ApplicationTokenHeader, PiqWebApplicationFactory.ApplicationToken);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            MockEntraWebApplicationFactory.CreateToken(
                [PiqCapabilities.OpportunityRead, PiqCapabilities.ThesisRead]));

        var response = await client.GetAsync("/api/security/me");
        response.EnsureSuccessStatusCode();

        var principal = await response.Content.ReadFromJsonAsync<SecurityEndpoints.PrincipalResponse>();

        Assert.NotNull(principal);
        Assert.Equal(MockEntraWebApplicationFactory.UserName, principal!.Name);
        Assert.Contains(PiqCapabilities.OpportunityRead, principal.Capabilities);
        Assert.DoesNotContain(PiqCapabilities.ThesisModify, principal.Capabilities);
    }
}
