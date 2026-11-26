using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WI-0146</c> and <c>WI-0147</c> against the real system of record: the calibration loop reads the stored
/// assessments and the recorded outcomes, proposes at most a bounded move, names the weight version it would create, and
/// records the proposal in the Digital Investment Memory <em>without</em> changing a single stored score — while a cohort
/// whose record cannot support a proposal is refused with its counts, and the analyst who may compute analytics may not
/// write the lesson.
/// </summary>
[Trait("Category", "Integration")]
public sealed class MoifCalibrationRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence, memory and analytics wiring.</param>
    public MoifCalibrationRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheLoopProposesOverTheRecordedOutcomesAndChangesNoStoredScore()
    {
        var symbols = Enumerable.Range(0, 8).Select(_ => CanonicalSeed.NewSymbol()).ToArray();
        var opportunities = new List<Guid>(symbols.Length);

        try
        {
            using var manager = await ManagerAsync();

            for (var index = 0; index < symbols.Length; index++)
            {
                var symbol = symbols[index];
                var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
                opportunities.Add(opportunityId);

                await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, Series(40, index), FirstSession);

                // Reported statements differ per opportunity too, so the security-strength dimension carries evidence
                // that varies with the outcome the loop reads rather than a column of identical scores.
                await CanonicalSeed.IngestCompanyFactsAsync(
                    _factory,
                    opportunityId,
                    symbol,
                    currentRevenue: 900m + (index * 40m),
                    priorRevenue: 800m);

                // One recorded forecast and one recorded outcome per opportunity, with the miss varying so the pairs
                // carry an outcome spread the coefficients can describe.
                var expectationId = await RecordExpectationAsync(manager, opportunityId, expected: 100m);
                await RecordOutcomeAsync(manager, opportunityId, expectationId, actual: 96m + (index * 2m));

                var assessment = await manager.PostAsJsonAsync(
                    $"/api/opportunities/{opportunityId}/metrics/assessments",
                    new { });
                Assert.Equal(HttpStatusCode.OK, assessment.StatusCode);
            }

            var before = await ReadStoredScoresAsync(manager, opportunities);

            var ids = string.Join(',', opportunities);
            var response = await manager.PostAsJsonAsync($"/api/analytics/moif/calibration?ids={ids}", new { });
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            Assert.Equal(8, root.GetProperty("pairCount").GetInt32());
            Assert.Equal(7, root.GetProperty("diagnostics").GetArrayLength());
            Assert.Equal("MOIF-W1", root.GetProperty("fromVersion").GetString());
            Assert.Equal("MOIF-W2", root.GetProperty("proposedVersion").GetString());
            Assert.Equal(64, root.GetProperty("evidenceFingerprint").GetString()!.Length);

            var isProposed = root.GetProperty("isProposed").GetBoolean();

            // The seeded cohort is deliberately built so the record separates the dimensions: eight assessments whose
            // sub-scores and outcomes differ, which is what a proposal needs.
            Assert.True(
                isProposed,
                $"the loop did not propose over the seeded record: {root.GetProperty("reason").GetString()}");

            Assert.Equal(JsonValueKind.Null, root.GetProperty("reason").ValueKind);
            Assert.True(root.GetProperty("isRecorded").GetBoolean());
            Assert.NotEqual(Guid.Empty, root.GetProperty("memoryRecordId").GetGuid());
            Assert.NotEmpty(root.GetProperty("changes").EnumerateArray());

            foreach (var change in root.GetProperty("changes").EnumerateArray())
            {
                // A bounded step: two points of the 0–100 score, never more.
                Assert.Equal(2m, Math.Abs(change.GetProperty("deltaPoints").GetDecimal()));
            }

            // Nothing was applied: the scores the platform stored before the proposal are the scores it stores after it.
            var after = await ReadStoredScoresAsync(manager, opportunities);
            Assert.Equal(before, after);
        }
        finally
        {
            foreach (var symbol in symbols)
            {
                await CanonicalSeed.DeleteAsync(_factory, symbol);
            }
        }
    }

    [Fact]
    public async Task ACohortWithoutEnoughRecordedOutcomesIsRefusedWithItsCount()
    {
        var firstSymbol = CanonicalSeed.NewSymbol();
        var secondSymbol = CanonicalSeed.NewSymbol();

        try
        {
            var first = await CanonicalSeed.CreateOpportunityAsync(_factory, firstSymbol);
            var second = await CanonicalSeed.CreateOpportunityAsync(_factory, secondSymbol);

            using var manager = await ManagerAsync();

            var response = await manager.PostAsJsonAsync($"/api/analytics/moif/calibration?ids={first},{second}", new { });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = document.RootElement;

            Assert.False(root.GetProperty("isProposed").GetBoolean());
            Assert.Equal(0, root.GetProperty("pairCount").GetInt32());
            Assert.Contains("holds 0 outcome pair(s)", root.GetProperty("reason").GetString(), StringComparison.Ordinal);
            Assert.Contains("at least 8", root.GetProperty("reason").GetString(), StringComparison.Ordinal);
            Assert.False(root.GetProperty("isRecorded").GetBoolean());
            Assert.Contains("not a lesson", root.GetProperty("recordReason").GetString(), StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, firstSymbol);
            await CanonicalSeed.DeleteAsync(_factory, secondSymbol);
        }
    }

    [Fact]
    public async Task TheAnalystMayComputeAnalyticsButMayNotWriteTheLesson()
    {
        var firstSymbol = CanonicalSeed.NewSymbol();
        var secondSymbol = CanonicalSeed.NewSymbol();

        try
        {
            var first = await CanonicalSeed.CreateOpportunityAsync(_factory, firstSymbol);
            var second = await CanonicalSeed.CreateOpportunityAsync(_factory, secondSymbol);

            using var analyst = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.AnalystUserName,
                PiqWebApplicationFactory.AnalystPassword);

            // Recording the proposal is a write: the analyst holds Analytics.Execute and not Thesis.Modify, so the
            // route refuses before it computes anything.
            var response = await analyst.PostAsJsonAsync($"/api/analytics/moif/calibration?ids={first},{second}", new { });
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

            using var anonymous = _factory.CreateClient();
            anonymous.DefaultRequestHeaders.Add(
                PiqSecurityHeaders.ApplicationToken,
                PiqWebApplicationFactory.ApplicationToken);

            var withoutToken = await anonymous.PostAsJsonAsync($"/api/analytics/moif/calibration?ids={first},{second}", new { });
            Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, firstSymbol);
            await CanonicalSeed.DeleteAsync(_factory, secondSymbol);
        }
    }

    private static readonly DateTimeOffset FirstSession = new(2025, 12, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>A recorded series whose shape differs per opportunity, so the sub-scores the loop reads differ too.</summary>
    private static decimal[] Series(int sessions, int seed) =>
        Enumerable.Range(0, sessions)
            .Select(index =>
            {
                var wave = ((index * (seed % 3 + 1)) % 7) - 3m;
                var trend = (seed % 2 == 0 ? 0.5m : -0.4m) * index;
                return Math.Round(120m + trend + (wave * 1.5m), 4, MidpointRounding.AwayFromZero);
            })
            .ToArray();

    private static async Task<IReadOnlyList<string>> ReadStoredScoresAsync(HttpClient client, IEnumerable<Guid> opportunities)
    {
        var scores = new List<string>();

        foreach (var opportunityId in opportunities)
        {
            var response = await client.GetAsync($"/api/opportunities/{opportunityId}/metrics");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var metrics = document.RootElement.GetProperty("metrics");

            scores.Add(string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"{Metric(metrics, "opportunityScore")}|{Metric(metrics, "riskScore")}|{Metric(metrics, "confidenceScore")}"));
        }

        return scores;
    }

    private static string Metric(JsonElement metrics, string name) =>
        metrics.GetProperty(name).GetDecimal().ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);

    private static async Task<Guid> RecordExpectationAsync(HttpClient client, Guid opportunityId, decimal expected)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/opportunities/{opportunityId}/expectations",
            new { expectationType = "Revenue", expectedValue = expected });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var recorded = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return recorded.RootElement.GetProperty("expectationId").GetGuid();
    }

    private static async Task RecordOutcomeAsync(HttpClient client, Guid opportunityId, Guid expectationId, decimal actual)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/opportunities/{opportunityId}/expectations/{expectationId}/outcome",
            new { actualValue = actual });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private Task<HttpClient> ManagerAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);
}
