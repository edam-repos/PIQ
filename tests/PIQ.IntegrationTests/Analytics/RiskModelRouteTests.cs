using System.Net;
using System.Text.Json;
using PIQ.Domain.Analytics;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WI-0140</c> … <c>WI-0143</c> against the real system of record: the model is fitted over rows the record
/// actually holds, its hold-out is measured on a later period than its training rows, the estimate it serves carries that
/// error, a history too thin to fit is a named absence with its counts, the analogue search never compares a window with
/// its own neighbours, and the capabilities are the ones the vocabulary names.
/// </summary>
[Trait("Category", "Integration")]
public sealed class RiskModelRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and analytics wiring.</param>
    public RiskModelRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheModelIsFittedOverTheRecordedWindowsAndItsHoldOutIsStated()
    {
        var firstSymbol = CanonicalSeed.NewSymbol();
        var secondSymbol = CanonicalSeed.NewSymbol();

        try
        {
            var first = await CanonicalSeed.CreateOpportunityAsync(_factory, firstSymbol);
            var second = await CanonicalSeed.CreateOpportunityAsync(_factory, secondSymbol);

            await CanonicalSeed.IngestBarsAsync(_factory, first, firstSymbol, Series(40, seed: 3, drift: 0.6m), FirstSession);
            await CanonicalSeed.IngestBarsAsync(_factory, second, secondSymbol, Series(40, seed: 7, drift: -0.3m), FirstSession);

            using var manager = await ManagerAsync();

            var response = await manager.GetAsync(
                $"/api/analytics/risk-model?ids={first},{second}&window=10&horizon=5");
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            Assert.True(root.GetProperty("isAssessable").GetBoolean());
            Assert.Equal(JsonValueKind.Null, root.GetProperty("reason").ValueKind);

            var coverage = root.GetProperty("coverage");
            Assert.Equal(2, coverage.GetProperty("members").GetInt32());
            Assert.Equal(2, coverage.GetProperty("membersWithWindows").GetInt32());
            Assert.True(coverage.GetProperty("observations").GetInt32() >= RiskModelCalculator.MinimumRows);
            Assert.Equal(10, coverage.GetProperty("windowSessions").GetInt32());
            Assert.Equal(5, coverage.GetProperty("horizonSessions").GetInt32());

            var split = root.GetProperty("split");
            var training = split.GetProperty("trainingRows").GetInt32();
            var holdOut = split.GetProperty("holdOutRows").GetInt32();
            var embargoed = split.GetProperty("embargoedRows").GetInt32();

            Assert.True(training >= RiskModelCalculator.MinimumTrainingRows);
            Assert.True(holdOut >= RiskModelCalculator.MinimumHoldOutRows);
            Assert.Equal(coverage.GetProperty("observations").GetInt32(), training + holdOut + embargoed);

            // The hold-out begins strictly after every training row's recorded outcome ends: no shuffle, no look-ahead.
            Assert.True(
                split.GetProperty("trainingEndsBy").GetDateTime() < split.GetProperty("holdOutStartsOn").GetDateTime());

            Assert.Equal(3, root.GetProperty("coefficients").GetArrayLength());
            Assert.Equal(2, root.GetProperty("estimates").GetArrayLength());

            var error = root.GetProperty("holdOutMeanAbsoluteError").GetDecimal();
            foreach (var estimate in root.GetProperty("estimates").EnumerateArray())
            {
                Assert.True(estimate.GetProperty("estimatedVolatilityPercent").GetDecimal() >= 0m);
                Assert.Equal(error, estimate.GetProperty("statedErrorPercent").GetDecimal());
            }

            Assert.Equal(64, root.GetProperty("evidenceFingerprint").GetString()!.Length);
            Assert.Contains("not a forecast of price", root.GetProperty("note").GetString(), StringComparison.Ordinal);

            // The same recorded rows reproduce the same split, coefficients and digest.
            var again = await manager.GetAsync(
                $"/api/analytics/risk-model?ids={first},{second}&window=10&horizon=5");
            using var repeated = JsonDocument.Parse(await again.Content.ReadAsStringAsync());

            Assert.Equal(
                root.GetProperty("evidenceFingerprint").GetString(),
                repeated.RootElement.GetProperty("evidenceFingerprint").GetString());
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, firstSymbol);
            await CanonicalSeed.DeleteAsync(_factory, secondSymbol);
        }
    }

    [Fact]
    public async Task ARecordTooThinToFitIsANamedAbsenceWithItsCounts()
    {
        var firstSymbol = CanonicalSeed.NewSymbol();
        var secondSymbol = CanonicalSeed.NewSymbol();

        try
        {
            // The aggregate's own two bars are all either opportunity holds, so no window exists.
            var first = await CanonicalSeed.CreateOpportunityAsync(_factory, firstSymbol);
            var second = await CanonicalSeed.CreateOpportunityAsync(_factory, secondSymbol);

            using var manager = await ManagerAsync();

            var response = await manager.GetAsync($"/api/analytics/risk-model?ids={first},{second}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = document.RootElement;

            Assert.False(root.GetProperty("isAssessable").GetBoolean());
            Assert.Contains("supports 0 window(s)", root.GetProperty("reason").GetString(), StringComparison.Ordinal);
            Assert.Empty(root.GetProperty("estimates").EnumerateArray());

            var absences = root.GetProperty("coverage").GetProperty("absences").EnumerateArray().ToArray();
            Assert.Equal(2, absences.Length);
            Assert.All(absences, absence => Assert.Contains("holds 2 recorded session(s)", absence.GetString()!, StringComparison.Ordinal));
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, firstSymbol);
            await CanonicalSeed.DeleteAsync(_factory, secondSymbol);
        }
    }

    [Fact]
    public async Task AnIdentifierThatResolvesToNothingIsReportedBesideTheRead()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            var unknown = Guid.NewGuid();

            using var manager = await ManagerAsync();

            var response = await manager.GetAsync($"/api/analytics/risk-model?ids={opportunityId},{unknown}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var missing = document.RootElement.GetProperty("missingOpportunityIds").EnumerateArray().ToArray();

            var reported = Assert.Single(missing);
            Assert.Equal(unknown, reported.GetGuid());
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheAnalogueSearchEndsEveryWindowBeforeTheOneItComparesTo()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, Series(60, seed: 5, drift: 0.4m), FirstSession);

            using var manager = await ManagerAsync();

            var response = await manager.GetAsync(
                $"/api/opportunities/{opportunityId}/analogues?window=10&horizon=5&count=4");
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            Assert.True(root.GetProperty("isAssessable").GetBoolean());
            Assert.Equal(4, root.GetProperty("analogues").GetArrayLength());

            var windowStart = root.GetProperty("windowStart").GetDateTime();
            var distances = new List<decimal>();

            foreach (var analogue in root.GetProperty("analogues").EnumerateArray())
            {
                Assert.True(analogue.GetProperty("windowEnd").GetDateTime() < windowStart);
                Assert.True(analogue.GetProperty("outcomeEnd").GetDateTime() > analogue.GetProperty("windowEnd").GetDateTime());
                distances.Add(analogue.GetProperty("pathDistance").GetDecimal());
            }

            Assert.Equal(distances.OrderBy(distance => distance).ToArray(), distances);
            Assert.Contains("not a forecast", root.GetProperty("note").GetString(), StringComparison.Ordinal);
            Assert.Equal(64, root.GetProperty("evidenceFingerprint").GetString()!.Length);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheAnalystMayReadAnaloguesButNotTheCohortRiskModel()
    {
        var firstSymbol = CanonicalSeed.NewSymbol();
        var secondSymbol = CanonicalSeed.NewSymbol();

        try
        {
            var first = await CanonicalSeed.CreateOpportunityAsync(_factory, firstSymbol);
            var second = await CanonicalSeed.CreateOpportunityAsync(_factory, secondSymbol);

            using var analyst = await AnalystAsync();
            using var anonymous = _factory.CreateClient();
            anonymous.DefaultRequestHeaders.Add(
                PiqSecurityHeaders.ApplicationToken,
                PiqWebApplicationFactory.ApplicationToken);

            // Risk.Execute is the vocabulary of a cohort risk read (DEC-109); the analyst holds Analytics.Execute only.
            var model = await analyst.GetAsync($"/api/analytics/risk-model?ids={first},{second}");
            Assert.Equal(HttpStatusCode.Forbidden, model.StatusCode);

            var analogues = await analyst.GetAsync($"/api/opportunities/{first}/analogues");
            Assert.Equal(HttpStatusCode.OK, analogues.StatusCode);

            var withoutToken = await anonymous.GetAsync($"/api/opportunities/{first}/analogues");
            Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, firstSymbol);
            await CanonicalSeed.DeleteAsync(_factory, secondSymbol);
        }
    }

    private static readonly DateTimeOffset FirstSession = new(2025, 12, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>A recorded series with a repeating shape and a drift, so windows differ without a random seed.</summary>
    private static decimal[] Series(int sessions, int seed, decimal drift) =>
        Enumerable.Range(0, sessions)
            .Select(index =>
            {
                var wave = ((index + seed) % 6) - 2.5m;
                var step = wave * 0.8m + drift;
                return Math.Round(100m + (index * step), 4, MidpointRounding.AwayFromZero);
            })
            .ToArray();

    private Task<HttpClient> ManagerAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

    private Task<HttpClient> AnalystAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);
}
