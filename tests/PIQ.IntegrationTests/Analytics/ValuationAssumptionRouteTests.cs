using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PIQ.Application.Analytics;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WAVE-4.3</c> over HTTP (<c>WI-0243</c>, <c>WI-0244</c>, <c>WI-0261</c>): the first authoring writes version 1 and
/// a replacement writes version 2 while version 1 stays readable, every refusal answers 400 naming its parameter, the read
/// is <c>Opportunity.Read</c> and the write is <c>Thesis.Modify</c>, and the cohort read takes the analyst's authored peers
/// when the current set names them.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ValuationAssumptionRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();
    private static readonly DateTime PeerDate = new(2026, 11, 30);

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence wiring.</param>
    public ValuationAssumptionRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheFirstAuthoringWritesVersionOneAndAReplacementWritesVersionTwo()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            using var client = await PmAsync();

            var first = await client.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/valuation/assumptions",
                Complete("Initial statement, from the FY2026 model."));

            var firstBody = await first.Content.ReadAsStringAsync();
            Assert.True(first.StatusCode == HttpStatusCode.Created, $"{(int)first.StatusCode}: {firstBody}");

            var version1 = JsonSerializer.Deserialize<ValuationAssumptionSetModel>(firstBody, Options)!;
            Assert.Equal(1, version1.Version);
            Assert.Equal("Development Portfolio Manager", version1.Author);
            Assert.Equal(0.20m, version1.MarginOfSafety);
            Assert.Equal(5, version1.HorizonYears);
            Assert.Equal(3, version1.Scenarios.Count);
            Assert.Equal(64, version1.Fingerprint.Length);
            Assert.Equal("P/E", Assert.Single(version1.Peers).Metric);

            var replacement = Complete("Restated after the 10-K: the intangibles came in higher.");
            replacement["marginOfSafety"] = 0.25m;
            replacement["intangibles"] = 125_000_000m;

            var second = await client.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/valuation/assumptions",
                replacement);

            var secondBody = await second.Content.ReadAsStringAsync();
            Assert.True(second.StatusCode == HttpStatusCode.Created, $"{(int)second.StatusCode}: {secondBody}");

            var version2 = JsonSerializer.Deserialize<ValuationAssumptionSetModel>(secondBody, Options)!;
            Assert.Equal(2, version2.Version);
            Assert.Equal(0.25m, version2.MarginOfSafety);
            Assert.Equal(125_000_000m, version2.Intangibles);
            Assert.NotEqual(version1.Fingerprint, version2.Fingerprint);

            // The read serves the current version and every version's audit line.
            var read = await client.GetFromJsonAsync<ValuationAssumptionsModel>(
                $"/api/opportunities/{opportunityId}/valuation/assumptions",
                Options);

            Assert.NotNull(read);
            Assert.Null(read!.Absence);
            Assert.Equal(2, read.Active!.Version);
            Assert.Equal(2, read.Versions.Count);
            Assert.False(read.Versions[0].IsCurrent);
            Assert.NotNull(read.Versions[0].SupersededAt);
            Assert.Equal("Development Portfolio Manager", read.Versions[0].SupersededBy);
            Assert.True(read.Versions[1].IsCurrent);
            Assert.Equal(version2.Fingerprint, read.Versions[1].Fingerprint);

            // Version 1 stays readable by number, with the numbers it was authored with — a replacement supersedes, it
            // does not edit.
            var earlier = await client.GetFromJsonAsync<ValuationAssumptionsModel>(
                $"/api/opportunities/{opportunityId}/valuation/assumptions?version=1",
                Options);

            Assert.NotNull(earlier);
            Assert.Null(earlier!.Absence);
            Assert.Equal(1, earlier.Active!.Version);
            Assert.Equal(0.20m, earlier.Active.MarginOfSafety);
            Assert.Equal(0m, earlier.Active.Intangibles);
            Assert.Equal("Initial statement, from the FY2026 model.", earlier.Active.Reason);
            Assert.Equal(version1.Fingerprint, earlier.Active.Fingerprint);

            // A version that was never written is named, never invented.
            var absent = await client.GetFromJsonAsync<ValuationAssumptionsModel>(
                $"/api/opportunities/{opportunityId}/valuation/assumptions?version=9",
                Options);

            Assert.NotNull(absent);
            Assert.Null(absent!.Active);
            Assert.Contains("No version 9", absent.Absence!, StringComparison.Ordinal);
            Assert.Equal(2, absent.Versions.Count);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheAbsenceOfASetIsNamedRatherThanServedAsAnEmptyOne()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            using var client = await AnalystAsync();

            var read = await client.GetFromJsonAsync<ValuationAssumptionsModel>(
                $"/api/opportunities/{opportunityId}/valuation/assumptions",
                Options);

            Assert.NotNull(read);
            Assert.Null(read!.Active);
            Assert.Empty(read.Versions);
            Assert.Contains("No assumption set is recorded", read.Absence!, StringComparison.Ordinal);
            Assert.Contains("provisional default", read.Absence!, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task EveryRefusalAnswersFourHundredNamingItsParameter()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            using var client = await PmAsync();
            var route = $"/api/opportunities/{opportunityId}/valuation/assumptions";

            // A blank parameter is named, never defaulted.
            var missingHorizon = Complete();
            missingHorizon.Remove("horizonYears");
            await Refused(client, route, missingHorizon, "horizonYears");

            var missingPreferredEquity = Complete();
            missingPreferredEquity.Remove("preferredEquity");
            await Refused(client, route, missingPreferredEquity, "preferredEquity");

            // Probabilities that do not sum to one are refused naming the sum.
            var sum = Complete();
            sum["scenarios"] = Scenarios((0.30, 0.50, 0.30), (0.08, 0.08, 0.08), (0.10, 0.10, 0.10));
            var sumRefusal = await Refused(client, route, sum, "probabilities");
            Assert.Contains("1.100000", sumRefusal, StringComparison.Ordinal);

            // A probability outside (0, 1] has its own reason.
            var outside = Complete();
            outside["scenarios"] = Scenarios((0.00, 0.75, 0.25), (0.08, 0.08, 0.08), (0.10, 0.10, 0.10));
            var outsideRefusal = await Refused(client, route, outside, "scenarios[Bear].probability");
            Assert.Contains("above 0 and at most 1", outsideRefusal, StringComparison.Ordinal);

            // A non-positive horizon has its own reason.
            var horizon = Complete();
            horizon["horizonYears"] = 0;
            var horizonRefusal = await Refused(client, route, horizon, "horizonYears");
            Assert.Contains("at least 1 year", horizonRefusal, StringComparison.Ordinal);

            // A margin outside (0, 1) is a 400 naming marginOfSafety (DEC-185 point 7): zero states no margin of safety at
            // all, and one would make the maximum price zero.
            var noMargin = Complete();
            noMargin["marginOfSafety"] = 0m;
            var marginRefusal = await Refused(client, route, noMargin, "marginOfSafety");
            Assert.Contains("strictly between 0 and 1", marginRefusal, StringComparison.Ordinal);

            var wholeMargin = Complete();
            wholeMargin["marginOfSafety"] = 1m;
            await Refused(client, route, wholeMargin, "marginOfSafety");

            // A discount rate that is not strictly above the terminal growth rate names both rates.
            var discount = Complete();
            discount["terminalGrowthRate"] = 0.10m;
            discount["scenarios"] = Scenarios((0.25, 0.50, 0.25), (0.08, 0.08, 0.08), (0.09, 0.10, 0.11));
            var discountRefusal = await Refused(client, route, discount, "scenarios[Base].discountRate");
            Assert.Contains("strictly above", discountRefusal, StringComparison.Ordinal);

            // Method weights that do not sum to one name the sum.
            var weights = Complete();
            weights["peerMultipleWeight"] = 0.4m;
            weights["discountedCashFlowWeight"] = 0.5m;
            weights["dividendDiscountWeight"] = 0.3m;
            var weightRefusal = await Refused(client, route, weights, "methodWeights");
            Assert.Contains("1.200000", weightRefusal, StringComparison.Ordinal);

            // A peer reference with no source names the field.
            var peer = Complete();
            peer["peers"] = new object[] { Peer("YUM", 22.5m, source: null), Peer("QSR", 18m, "Broker consensus"), Peer("WING", 31.25m, "Company filings") };
            await Refused(client, route, peer, "peers[0].source");

            // A write with no reason is refused: a version is an opinion someone will be asked about.
            var noReason = Complete();
            noReason.Remove("reason");
            await Refused(client, route, noReason, "reason");

            // Nothing above was recorded.
            var read = await client.GetFromJsonAsync<ValuationAssumptionsModel>(
                route,
                Options);

            Assert.Null(read!.Active);
            Assert.Empty(read.Versions);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnAnalystReadsTheSetAndCannotAuthorOne()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            var route = $"/api/opportunities/{opportunityId}/valuation/assumptions";

            using var pm = await PmAsync();
            var authored = await pm.PostAsJsonAsync(route, Complete("Initial statement."));
            Assert.Equal(HttpStatusCode.Created, authored.StatusCode);

            using var analyst = await AnalystAsync();
            var read = await analyst.GetAsync(route);
            Assert.Equal(HttpStatusCode.OK, read.StatusCode);

            var refused = await analyst.PostAsJsonAsync(route, Complete("An analyst's attempt."));
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

            using var anonymous = _factory.CreateClient();
            anonymous.DefaultRequestHeaders.Add(
                PiqSecurityHeaders.ApplicationToken,
                PiqWebApplicationFactory.ApplicationToken);

            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(route)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync(route, Complete())).StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnUnknownOpportunityAnswersNotFoundOnBothRoutes()
    {
        using var client = await PmAsync();
        var unknown = Guid.NewGuid();

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/opportunities/{unknown}/valuation/assumptions")).StatusCode);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PostAsJsonAsync($"/api/opportunities/{unknown}/valuation/assumptions", Complete())).StatusCode);
    }

    [Fact]
    public async Task TheAuthoredPeersAreTheCohortWhenTheSetNamesThem()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            using var client = await PmAsync();

            var body = Complete("The peer list the workbook uses.");
            body["peers"] = new object[]
            {
                Peer("YUM", 22.5m, "Broker consensus, 30 November 2026", "Franchise mix differs."),
                Peer("QSR", 18.0m, "Broker consensus, 30 November 2026"),
                Peer("WING", 31.25m, "Company filings, FY2026", "Wingstop has higher growth; franchise mix differs."),
            };

            var authored = await client.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/valuation/assumptions",
                body);

            Assert.Equal(HttpStatusCode.Created, authored.StatusCode);

            var cohort = await client.GetFromJsonAsync<ValuationCohortModel>(
                $"/api/opportunities/{opportunityId}/valuation/cohort",
                Options);

            Assert.NotNull(cohort);
            Assert.Contains("authored by the analyst", cohort!.Basis, StringComparison.Ordinal);
            Assert.Contains("version 1", cohort.Basis, StringComparison.Ordinal);
            Assert.Empty(cohort.Rows);

            Assert.Equal(3, cohort.AuthoredPeers.Count);
            Assert.All(cohort.AuthoredPeers, peer => Assert.Equal("P/E", peer.Metric));

            var winstop = cohort.AuthoredPeers.Single(peer => peer.Symbol == "WING");
            Assert.Equal("Wingstop has higher growth; franchise mix differs.", winstop.Caveat);
            Assert.Equal(PeerDate, winstop.AsOf);
            Assert.Equal("Company filings, FY2026", winstop.Source);

            // One median per metric, over the three references that carry a number: 18.0, 22.5, 31.25.
            var median = Assert.Single(cohort.AuthoredMedians);
            Assert.Equal("P/E", median.Measure);
            Assert.True(median.IsAssessable);
            Assert.Equal(22.5m, median.Median);
            Assert.Equal(3, median.Count);
            Assert.Equal(18.0m, median.Minimum);
            Assert.Equal(31.25m, median.Maximum);

            // The tracked cohort was not read, and the read says so rather than serving an empty median as a fact.
            Assert.False(cohort.Pe.IsAssessable);
            Assert.Contains("not read", cohort.Pe.Reason, StringComparison.Ordinal);

            // A different opportunity with no authored set still takes the tracked cohort, and says which it used.
            var other = CanonicalSeed.NewSymbol();

            try
            {
                var otherId = await CanonicalSeed.CreateOpportunityAsync(_factory, other);
                var tracked = await client.GetFromJsonAsync<ValuationCohortModel>(
                    $"/api/opportunities/{otherId}/valuation/cohort",
                    Options);

                Assert.NotNull(tracked);
                Assert.Contains("Tracked opportunities", tracked!.Basis, StringComparison.Ordinal);
                Assert.Empty(tracked.AuthoredPeers);
                Assert.Empty(tracked.AuthoredMedians);
            }
            finally
            {
                await CanonicalSeed.DeleteAsync(_factory, other);
            }
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private static Dictionary<string, object?> Complete(string reason = "Initial statement.") =>
        new()
        {
            ["horizonYears"] = 5,
            ["terminalGrowthRate"] = 0.025m,
            ["marginOfSafety"] = 0.20m,
            ["preferredEquity"] = 0m,
            ["intangibles"] = 0m,
            ["peerMultipleWeight"] = 0.4m,
            ["discountedCashFlowWeight"] = 0.4m,
            ["dividendDiscountWeight"] = 0.2m,
            ["scenarios"] = Scenarios((0.25, 0.50, 0.25), (0.02, 0.08, 0.15), (0.09, 0.10, 0.11)),
            ["peers"] = new object[] { Peer("WING", 31.25m, "Company filings, FY2026", "Wingstop has higher growth; franchise mix differs.") },
            ["reason"] = reason,
        };

    private static object[] Scenarios(
        (double Bear, double Base, double Bull) probabilities,
        (double Bear, double Base, double Bull) growth,
        (double Bear, double Base, double Bull) discount) =>
    [
        Scenario("Bear", probabilities.Bear, growth.Bear, discount.Bear),
        Scenario("Base", probabilities.Base, growth.Base, discount.Base),
        Scenario("Bull", probabilities.Bull, growth.Bull, discount.Bull),
    ];

    private static Dictionary<string, object?> Scenario(
        string kind,
        double probability,
        double growth,
        double discount) =>
        new()
        {
            ["kind"] = kind,
            ["probability"] = probability,
            ["growthRate"] = growth,
            ["discountRate"] = discount,
            ["peerMultiple"] = 22.5m,
            ["dividendGrowthRate"] = 0.03m,
        };

    private static Dictionary<string, object?> Peer(
        string symbol,
        decimal multiple,
        string? source,
        string? caveat = null) =>
        new()
        {
            ["symbol"] = symbol,
            ["metric"] = "P/E",
            ["multiple"] = multiple,
            ["source"] = source,
            ["asOf"] = PeerDate,
            ["caveat"] = caveat,
        };

    private static async Task<string> Refused(
        HttpClient client,
        string route,
        Dictionary<string, object?> body,
        string parameter)
    {
        var response = await client.PostAsJsonAsync(route, body);
        var payload = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"{parameter}: {(int)response.StatusCode} {payload}");
        Assert.Contains(parameter, payload, StringComparison.Ordinal);

        return payload;
    }

    private Task<HttpClient> PmAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

    private Task<HttpClient> AnalystAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}
