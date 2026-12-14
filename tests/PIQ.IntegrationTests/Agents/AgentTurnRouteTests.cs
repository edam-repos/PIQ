using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PIQ.AgentEngine.Audit;
using PIQ.Domain.Security;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Agents;

/// <summary>
/// Proves <c>WAVE-6.1</c> (<c>WI-0306</c>): the recorded turns are served to the drawer with their explanation text, and the route is
/// guarded by the agent capability.
/// </summary>
[Trait("Category", "Integration")]
public sealed class AgentTurnRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production wiring.</param>
    public AgentTurnRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheTurns_WithoutTheApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/agents/turns")).StatusCode);
    }

    [Fact]
    public async Task TheTurns_ServeTheRecordedExplanationAndItsNote()
    {
        using var client = await PmAsync();

        var before = await client.GetFromJsonAsync<AgentTurnPage>("/api/agents/turns?take=5", Options);

        Assert.NotNull(before);
        Assert.Contains("in-process", before!.Note, StringComparison.OrdinalIgnoreCase);

        // A turn recorded by the host's sink is what the drawer reads: the explanation text travels, not only its fingerprint.
        var sink = _factory.Services.GetRequiredService<InMemoryAgentTurnAuditSink>();
        var correlation = Guid.NewGuid();

        await sink.RecordAsync(new AgentTurnRecord
        {
            TurnId = Guid.NewGuid(),
            CorrelationId = correlation,
            Role = PiqAgentRole.OpportunityAnalyst,
            Sender = PiqAgentRole.Historian,
            ModelId = "piq-deterministic-stub",
            RequestFingerprint = new string('a', 64),
            ResponseFingerprint = new string('b', 64),
            EvidenceFingerprint = new string('c', 64),
            Outcome = AgentTurnOutcome.Completed,
            Detail = "Completed.",
            AnswerText = "The recorded composite is explained by its evidence.",
            StartedAtUtc = DateTimeOffset.UtcNow,
            DurationMilliseconds = 12.5,
        });

        var after = await client.GetFromJsonAsync<AgentTurnPage>("/api/agents/turns?take=5", Options);

        Assert.NotNull(after);
        var turn = Assert.Single(after!.Turns, candidate => candidate.CorrelationId == correlation);
        Assert.Equal("OpportunityAnalyst", turn.Role);
        Assert.Equal("Completed", turn.Outcome);
        Assert.Equal("The recorded composite is explained by its evidence.", turn.AnswerText);
        Assert.Equal(new string('c', 64), turn.EvidenceFingerprint);
    }

    private Task<HttpClient> PmAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());

        return options;
    }

    private sealed record AgentTurnPage(IReadOnlyList<AgentTurnModel> Turns, string Note);

    private sealed record AgentTurnModel(
        Guid TurnId,
        Guid CorrelationId,
        string Role,
        string Sender,
        string Outcome,
        string AnswerText,
        string EvidenceFingerprint);

    [Fact]
    public async Task TheRoles_ReconcileAgainstTheReadOnlySurface()
    {
        using var anonymous = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/agents/roles")).StatusCode);

        using var client = await PmAsync();

        var page = await client.GetFromJsonAsync<AgentRolePage>("/api/agents/roles", Options);

        Assert.NotNull(page);
        Assert.True(page!.IsConsistent);
        Assert.Empty(page.UnavailableTools);
        Assert.Equal(8, page.Roles.Count);
        Assert.Equal(5, page.AvailableTools.Count);
        Assert.All(page.Roles, role => Assert.Empty(role.UnavailableTools));
        Assert.Contains("read-only", page.Note, StringComparison.OrdinalIgnoreCase);
    }

    private sealed record AgentRolePage(
        IReadOnlyList<AgentRoleModel> Roles,
        IReadOnlyList<string> AvailableTools,
        IReadOnlyList<string> UnavailableTools,
        bool IsConsistent,
        string Note);

    private sealed record AgentRoleModel(
        string Role,
        string Name,
        string Purpose,
        IReadOnlyList<string> Tools,
        IReadOnlyList<string> UnavailableTools);
}