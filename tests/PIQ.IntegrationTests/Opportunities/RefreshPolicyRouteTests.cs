using System.Net;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves the refresh-policy read against the real host (<c>WI-0212</c>, <c>DEC-154</c>): the application-token checkpoint, the
/// reader's capability, and a payload that names the tier in force — free defaults when the host says nothing.
/// </summary>
[Trait("Category", "Integration")]
public sealed class RefreshPolicyRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production wiring.</param>
    public RefreshPolicyRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ThePolicy_WithoutTheApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/refresh/policy")).StatusCode);
    }

    [Fact]
    public async Task ThePolicy_NamesTheTierAndItsBudget()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

        var response = await client.GetAsync("/api/refresh/policy");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // The analyst holds Opportunity.Read: reading the budget is not a write capability's privilege.
        Assert.Contains("subscription", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("callsPerDay", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("allowed", body, StringComparison.OrdinalIgnoreCase);
    }
}
