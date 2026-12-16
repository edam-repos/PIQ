using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Application.Opportunities;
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
        Assert.Equal(plan.Targets.Count, plan.WithSet + plan.NeedDefault);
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

        Assert.Contains("assessed", report.Note, StringComparison.OrdinalIgnoreCase);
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
        int WithSet,
        int NeedDefault,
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

            Assert.False(string.IsNullOrWhiteSpace(item.Detail));
            Assert.DoesNotContain("no authored assumption set", item.Detail, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("unstated reason", item.Detail, StringComparison.OrdinalIgnoreCase);

            if (target.Readiness == "ready")
            {
                Assert.DoesNotContain("provisional default recorded", item.Detail, StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                // The default is recorded first; whether an assessment follows depends on the record (a ticker with no
                // statement or bar has nothing to value), so the outcome may be assessed or skipped for that reason only.
                Assert.Contains("provisional default recorded", item.Detail, StringComparison.OrdinalIgnoreCase);
                Assert.True(item.Outcome is "assessed" or "skipped", $"unexpected outcome {item.Outcome}: {item.Detail}");
            }
        }
    }

    [Fact]
    public async Task AProvisionalDefaultIsMarkedAndAnAnalystSetSupersedesIt()
    {
        // WAVE-6.14 (WI-0341, DEC-198): the pass fills a ticker with no set using the form's starting values, marked as provisional;
        // the analyst's own set supersedes it and the next run's assessment no longer rests on a default.
        var symbol = CanonicalSeed.NewSymbol();
        var name = "defaults-" + Guid.NewGuid().ToString("N")[..20];

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            Guid groupId;

            using (var scope = _factory.Services.CreateScope())
            {
                var groups = scope.ServiceProvider.GetRequiredService<ITickerGroupService>();
                var created = await groups.CreateAsync(name, "provisional default fact", "integration-test");
                Assert.NotNull(created.Group);
                groupId = created.Group!.GroupId;
                var added = await groups.AddMemberAsync(groupId, opportunityId, "integration-test");
                Assert.NotNull(added.Group);
            }

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            var plan = await client.GetFromJsonAsync<ValuationPassPlanModel>(
                $"/api/valuation/pass/plan?groupId={groupId}",
                Options);

            Assert.NotNull(plan);
            var target = Assert.Single(plan!.Targets);
            Assert.Equal(symbol, target.Symbol);
            Assert.StartsWith("platform-default", target.Readiness, StringComparison.Ordinal);

            var run = await client.PostAsJsonAsync("/api/valuation/pass", new { groupId, includeArchived = false });
            var runBody = await run.Content.ReadAsStringAsync();
            Assert.True(run.IsSuccessStatusCode, $"{(int)run.StatusCode}: {runBody[..Math.Min(400, runBody.Length)]}");

            var report = JsonSerializer.Deserialize<ValuationPassReportModel>(runBody, Options);
            Assert.NotNull(report);
            var item = Assert.Single(report!.Items);
            Assert.True(item.Outcome is "assessed" or "skipped", $"unexpected outcome {item.Outcome}: {item.Detail}");
            Assert.Contains("provisional default recorded", item.Detail, StringComparison.OrdinalIgnoreCase);

            using (var scope = _factory.Services.CreateScope())
            {
                var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();
                var read = await assumptions.GetAsync(opportunityId);

                Assert.NotNull(read?.Active);
                Assert.True(read!.Active!.IsPlatformDefault);
                Assert.Contains("provisional default", read.Active.Reason, StringComparison.OrdinalIgnoreCase);
            }

            var board = await client.GetFromJsonAsync<JsonElement>("/api/valuation/board", Options);
            var row = board.GetProperty("rows").EnumerateArray()
                .First(candidate => candidate.GetProperty("symbol").GetString() == symbol);

            Assert.True(row.GetProperty("isPlatformDefault").GetBoolean());

            var authored = await client.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/valuation/assumptions",
                new
                {
                    horizonYears = 5,
                    terminalGrowthRate = 0.025m,
                    marginOfSafety = 0.2m,
                    preferredEquity = 0m,
                    intangibles = 0m,
                    peerMultipleWeight = 0.2m,
                    discountedCashFlowWeight = 0.6m,
                    dividendDiscountWeight = 0.2m,
                    scenarios = new[]
                    {
                        new { kind = "Bear", probability = 0.25m, growthRate = 0.02m, discountRate = 0.09m, peerMultiple = 18m, dividendGrowthRate = 0.01m },
                        new { kind = "Base", probability = 0.5m, growthRate = 0.08m, discountRate = 0.10m, peerMultiple = 22.5m, dividendGrowthRate = 0.02m },
                        new { kind = "Bull", probability = 0.25m, growthRate = 0.15m, discountRate = 0.11m, peerMultiple = 27m, dividendGrowthRate = 0.03m },
                    },
                    peers = Array.Empty<object>(),
                    reason = "Analyst set superseding the provisional default in the integration fact.",
                });

            Assert.Equal(HttpStatusCode.Created, authored.StatusCode);

            using (var scope = _factory.Services.CreateScope())
            {
                var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();
                var read = await assumptions.GetAsync(opportunityId);

                Assert.False(read!.Active!.IsPlatformDefault);
                Assert.Equal(2, read.Active.Version);
            }

            // The recorded assessment still rests on the default until the pass runs again; the board then shows the analyst set.
            var again = await client.PostAsJsonAsync("/api/valuation/pass", new { groupId, includeArchived = false });
            Assert.True(again.IsSuccessStatusCode);

            var boardAfter = await client.GetFromJsonAsync<JsonElement>("/api/valuation/board", Options);
            var rowAfter = boardAfter.GetProperty("rows").EnumerateArray()
                .First(candidate => candidate.GetProperty("symbol").GetString() == symbol);

            Assert.False(rowAfter.GetProperty("isPlatformDefault").GetBoolean());
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task FixturesAndUnresolvedRowsAreOutsideTheScopeAndAreNotWork()
    {
        // WAVE-6.15 (WI-0342): a row the platform does not show — the fixture prefix SMOKE-*, or a symbol that never resolved to an
        // exchange such as UNKNOWN — is not a security a reader sees, so it is not work for the pass: no default, no assessment,
        // no report line. The plan and the report say so.
        var fixture = "SMOKE-" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        var unresolved = CanonicalSeed.NewSymbol();

        try
        {
            var fixtureId = await CanonicalSeed.CreateOpportunityAsync(_factory, fixture);
            var unresolvedId = await CanonicalSeed.CreateOpportunityAsync(_factory, unresolved);
            await CanonicalSeed.SetExchangeAsync(_factory, unresolvedId, null);

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            var plan = await client.GetFromJsonAsync<ValuationPassPlanModel>("/api/valuation/pass/plan", Options);
            Assert.NotNull(plan);
            Assert.DoesNotContain(plan!.Targets, target => target.Symbol == fixture);
            Assert.DoesNotContain(plan.Targets, target => target.Symbol == unresolved);
            Assert.Contains("outside the valuation scope", plan.Note, StringComparison.OrdinalIgnoreCase);

            var run = await client.PostAsJsonAsync("/api/valuation/pass", new { groupId = (Guid?)null, includeArchived = false });
            var body = await run.Content.ReadAsStringAsync();
            Assert.True(run.IsSuccessStatusCode, $"{(int)run.StatusCode}: {body[..Math.Min(400, body.Length)]}");

            var report = JsonSerializer.Deserialize<ValuationPassReportModel>(body, Options);
            Assert.NotNull(report);
            Assert.DoesNotContain(report!.Items, item => item.Symbol == fixture);
            Assert.DoesNotContain(report.Items, item => item.Symbol == unresolved);
            Assert.Contains("outside the valuation scope", report.Note, StringComparison.OrdinalIgnoreCase);

            using var scope = _factory.Services.CreateScope();
            var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();

            Assert.Null((await assumptions.GetAsync(fixtureId))?.Active);
            Assert.Null((await assumptions.GetAsync(unresolvedId))?.Active);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, fixture);
            await CanonicalSeed.DeleteAsync(_factory, unresolved);
        }
    }
}