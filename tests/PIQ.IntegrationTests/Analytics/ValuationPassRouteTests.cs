using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WAVE-6.8</c> (<c>WI-0335</c>): the valuation pass plans its scope, assesses what has inputs, skips what does not with a reason, and refuses
/// an unknown group.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ValuationPassRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production wiring.</param>
    public ValuationPassRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ThePlanStatesItsScopeAndEachTickersReadinessBeforeItRuns()
    {
        using var client = await AnalystAsync();

        var plan = await client.GetFromJsonAsync<ValuationPassPlanModel>(
            "/api/valuation/pass/plan",
            Options);

        Assert.NotNull(plan);
        Assert.Null(plan!.GroupId);
        Assert.Contains("tracked", plan.Scope, StringComparison.OrdinalIgnoreCase);
        Assert.NotEmpty(plan.Targets);
        Assert.Equal(plan.Targets.Count, plan.Ready + plan.Skipped);
        Assert.All(plan.Targets, target => Assert.False(string.IsNullOrWhiteSpace(target.Symbol)));
        Assert.Contains("assess", plan.Note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TheRunAssessesWhatHasInputsAndNamesWhatItSkipped()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var plan = await client.GetFromJsonAsync<ValuationPassPlanModel>(
            "/api/valuation/pass/plan",
            Options);

        Assert.NotNull(plan);

        var response = await client.PostAsJsonAsync(
            "/api/valuation/pass",
            new { groupId = (Guid?)null, includeArchived = false });

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

        var report = JsonSerializer.Deserialize<ValuationPassReportModel>(body, Options);

        Assert.NotNull(report);
        Assert.Equal(plan!.Targets.Count, report!.Items.Count);
        Assert.Equal(report.Items.Count, report.Assessed + report.Skipped + report.Failed);

        foreach (var item in report.Items)
        {
            Assert.False(string.IsNullOrWhiteSpace(item.Outcome));
            Assert.False(string.IsNullOrWhiteSpace(item.Detail));
        }

        Assert.Contains("skipped", report.Note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AnUnknownGroupIsNotFoundAndAnAnonymousCallerIsUnauthorized()
    {
        using var client = await AnalystAsync();

        var notFound = await client.GetAsync($"/api/valuation/pass/plan?groupId={Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);

        using var anonymous = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/valuation/pass/plan")).StatusCode);
    }

    private Task<HttpClient> AnalystAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());

        return options;
    }

    private sealed record ValuationPassTargetModel(Guid OpportunityId, string Symbol, string Readiness);

    private sealed record ValuationPassPlanModel(
        Guid? GroupId,
        string Scope,
        IReadOnlyList<ValuationPassTargetModel> Targets,
        int Ready,
        int Skipped,
        string Note);

    private sealed record ValuationPassItemModel(string Symbol, string Outcome, string Detail);

    private sealed record ValuationPassReportModel(
        Guid? GroupId,
        string Scope,
        int Assessed,
        int Skipped,
        int Failed,
        IReadOnlyList<ValuationPassItemModel> Items,
        string Note);

    [Fact]
    public async Task AnEmptyScopeMeansAllTrackedAndAMalformedOneIsABadRequest()
    {
        // WAVE-6.9 (WI-0336): the board's picker sends an empty groupId for "All tracked". That is the default scope, not a binding
        // failure — and a malformed value is the caller's 400, not the server's 500.
        using var client = await AnalystAsync();

        var empty = await client.GetAsync("/api/valuation/pass/plan?groupId=&includeArchived=false");

        Assert.Equal(HttpStatusCode.OK, empty.StatusCode);

        var malformed = await client.GetAsync("/api/valuation/pass/plan?groupId=not-a-guid");

        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);

        var body = await malformed.Content.ReadAsStringAsync();
        Assert.Contains("not a ticker group identifier", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AReadyTickerIsActuallyAssessedAndANotReadyOneIsSkipped()
    {
        // WAVE-6.10 (WI-0337): the readiness the plan states and the outcome the run reports must agree. A ready ticker whose detail says
        // "no authored assumption set" (or "an unstated reason") means the pass lied about what it could do.
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var plan = await client.GetFromJsonAsync<ValuationPassPlanModel>("/api/valuation/pass/plan", Options);
        Assert.NotNull(plan);

        var response = await client.PostAsJsonAsync(
            "/api/valuation/pass",
            new { groupId = (Guid?)null, includeArchived = false });

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

        var report = JsonSerializer.Deserialize<ValuationPassReportModel>(body, Options);
        Assert.NotNull(report);

        var outcomes = report!.Items.ToDictionary(item => item.Symbol, StringComparer.Ordinal);

        foreach (var target in plan!.Targets)
        {
            var item = outcomes[target.Symbol];

            if (target.Readiness == "ready")
            {
                Assert.DoesNotContain("no authored assumption set", item.Detail, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("unstated reason", item.Detail, StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                Assert.Equal("skipped", item.Outcome);
                Assert.False(string.IsNullOrWhiteSpace(item.Detail));
            }
        }
    }
}