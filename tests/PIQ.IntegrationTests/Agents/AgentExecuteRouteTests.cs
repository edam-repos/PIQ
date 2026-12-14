using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Agents;

/// <summary>
/// Proves <c>WAVE-6.1</c> (<c>WI-0327</c>) against a host that drains its bus: the route raises a request from the platform, the hosted
/// loop runs the turn, and the recorded explanation comes back — end to end, with no live model.
/// </summary>
[Trait("Category", "Integration")]
public sealed class AgentExecuteRouteTests : IClassFixture<AgentExecuteRouteTests.EnabledAgentFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly EnabledAgentFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the engine and the turn loop switched on.</param>
    public AgentExecuteRouteTests(EnabledAgentFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheRouteRunsATurnFromThePlatformAndAnswersTheRecordedExplanation()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var response = await client.PostAsJsonAsync(
            "/api/agents/execute",
            new { agentRole = "OpportunityAnalyst", objective = "Explain the recorded composite." });

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

        var result = JsonSerializer.Deserialize<AgentExecuteResult>(body, Options);

        Assert.NotNull(result);
        Assert.Equal("OpportunityAnalyst", result!.Role);
        Assert.Equal("Completed", result.Outcome);
        Assert.False(string.IsNullOrWhiteSpace(result.AnswerText));
        Assert.NotEqual(Guid.Empty, result.CorrelationId);
        Assert.True(result.DurationMilliseconds >= 0);
    }

    [Fact]
    public async Task TheRouteRefusesThePlatformAsARole()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var response = await client.PostAsJsonAsync(
            "/api/agents/execute",
            new { agentRole = "Platform", objective = "Explain the recorded composite." });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());

        return options;
    }

    private sealed record AgentExecuteResult(
        Guid TurnId,
        Guid CorrelationId,
        string Role,
        string Outcome,
        string Detail,
        string AnswerText,
        string EvidenceFingerprint,
        double DurationMilliseconds);

    /// <summary>The test host with the engine and its loop switched on, so a turn really runs.</summary>
    public sealed class EnabledAgentFactory : PiqWebApplicationFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            // Program reads the transport eagerly while composing services, so the setting must be on the host's own
            // configuration rather than only in the app configuration the factory merges later.
            builder.UseSetting("PIQ:Agents:Bus:Transport", "inprocess");
            builder.UseSetting("PIQ:Agents:Enabled", "true");
            builder.UseSetting("PIQ:Agents:TurnLoop", "true");

            base.ConfigureWebHost(builder);

            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["PIQ:Agents:Enabled"] = "true",
                    ["PIQ:Agents:TurnLoop"] = "true",
                    // The in-process bus keeps this host's turn off the broker the hosted API is draining: a shared queue namespace
                    // would let the running container consume the request and record the turn in its own sink.
                    ["PIQ:Agents:Bus:Transport"] = "inprocess",
                }));
        }
    }
}
