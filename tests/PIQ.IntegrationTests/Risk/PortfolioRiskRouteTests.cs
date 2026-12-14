using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Risk;

/// <summary>
/// Proves <c>WI-0132</c> … <c>WI-0135</c> against the real system of record: the correlation matrix is computed over the
/// sessions a cohort actually shares, the concentration groups the recorded sectors on its stated equal-weight basis and
/// flags a breach, the exposure sums the recorded Greeks times the recorded open interest, an id that resolves to
/// nothing is reported rather than invented, and each route requires the capability it was filed under.
/// </summary>
[Trait("Category", "Integration")]
public sealed class PortfolioRiskRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence, ingestion and risk wiring.</param>
    public PortfolioRiskRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheCorrelationRouteComputesTheMatrixOverTheSessionsTheCohortShares()
    {
        var first = CanonicalSeed.NewSymbol();
        var second = CanonicalSeed.NewSymbol();
        var third = CanonicalSeed.NewSymbol();

        try
        {
            var closes = Enumerable.Range(0, 25).Select(index => 100m + (index % 5) * 3m).ToArray();
            var firstId = await CreateWithHistoryAsync(first, closes);
            var secondId = await CreateWithHistoryAsync(second, closes);
            var thirdId = await CreateWithHistoryAsync(
                third,
                Enumerable.Range(0, 25).Select(index => 50m + (index % 7)).ToArray());

            using var client = await PortfolioManagerAsync();

            var response = await client.GetAsync(
                $"/api/analytics/correlation?ids={firstId},{secondId},{thirdId}");
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

            var matrix = JsonSerializer.Deserialize<CorrelationMatrixModel>(body, Options);

            Assert.NotNull(matrix);
            Assert.Equal(3, matrix!.Members.Count);
            Assert.Equal(3, matrix.Pairs.Count);
            Assert.Empty(matrix.MissingOpportunityIds);
            Assert.Equal(20, matrix.MinimumSessions);
            Assert.Equal(64, matrix.EvidenceFingerprint.Length);

            // Two opportunities fed the same recorded closes have identical returns, so their coefficient is one.
            var identical = matrix.Pairs.Single(pair =>
                (pair.FirstSymbol == first && pair.SecondSymbol == second) ||
                (pair.FirstSymbol == second && pair.SecondSymbol == first));

            Assert.Equal(1.0000m, identical.Coefficient);
            Assert.Null(identical.Note);
            Assert.True(identical.SessionsUsed >= 20);
            Assert.NotNull(identical.FirstSession);
            Assert.NotNull(identical.LastSession);
            Assert.Equal(64, identical.EvidenceFingerprint.Length);

            // The diagonal is not served: it is a definition, not a measurement.
            Assert.DoesNotContain(matrix.Pairs, pair => pair.FirstSymbol == pair.SecondSymbol);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, first);
            await CanonicalSeed.DeleteAsync(_factory, second);
            await CanonicalSeed.DeleteAsync(_factory, third);
        }
    }

    [Fact]
    public async Task AnIdentifierThatResolvesToNothingIsReportedBesideTheMatrix()
    {
        var first = CanonicalSeed.NewSymbol();
        var second = CanonicalSeed.NewSymbol();
        var unknown = Guid.NewGuid();

        try
        {
            var closes = Enumerable.Range(0, 25).Select(index => 100m + (index % 4)).ToArray();
            var firstId = await CreateWithHistoryAsync(first, closes);
            var secondId = await CreateWithHistoryAsync(second, closes.Reverse().ToArray());

            using var client = await PortfolioManagerAsync();

            var matrix = await client.GetFromJsonAsync<CorrelationMatrixModel>(
                $"/api/analytics/correlation?ids={firstId},{secondId},{unknown}",
                Options);

            Assert.NotNull(matrix);
            Assert.Equal(2, matrix!.Members.Count);
            Assert.Single(matrix.Pairs);
            Assert.Equal(new[] { unknown }, matrix.MissingOpportunityIds);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, first);
            await CanonicalSeed.DeleteAsync(_factory, second);
        }
    }

    [Fact]
    public async Task ACohortOfOneIsRefusedWithItsReason()
    {
        using var client = await PortfolioManagerAsync();

        var response = await client.GetAsync($"/api/analytics/correlation?ids={Guid.NewGuid()}");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("at least 2", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheCorrelationRouteRequiresTheRiskExecuteCapability()
    {
        var first = CanonicalSeed.NewSymbol();
        var second = CanonicalSeed.NewSymbol();

        try
        {
            var closes = Enumerable.Range(0, 25).Select(index => 100m + index).ToArray();
            var firstId = await CreateWithHistoryAsync(first, closes);
            var secondId = await CreateWithHistoryAsync(second, closes.Reverse().ToArray());

            // The analyst holds Analytics.Execute but not Risk.Execute: a risk read is refused, not merely unlisted.
            using var analyst = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.AnalystUserName,
                PiqWebApplicationFactory.AnalystPassword);

            var response = await analyst.GetAsync($"/api/analytics/correlation?ids={firstId},{secondId}");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, first);
            await CanonicalSeed.DeleteAsync(_factory, second);
        }
    }

    [Fact]
    public async Task TheConcentrationRouteWeightsTheRecordedSectorsAndFlagsTheBreach()
    {
        var technologyOne = CanonicalSeed.NewSymbol();
        var technologyTwo = CanonicalSeed.NewSymbol();
        var energy = CanonicalSeed.NewSymbol();

        try
        {
            var closes = Enumerable.Range(0, 5).Select(index => 100m + index).ToArray();
            var firstId = await CreateWithHistoryAsync(technologyOne, closes, sector: "Technology");
            var secondId = await CreateWithHistoryAsync(technologyTwo, closes, sector: "Technology");
            var thirdId = await CreateWithHistoryAsync(energy, closes, sector: "Energy");

            using var client = await PortfolioManagerAsync();

            var concentration = await client.GetFromJsonAsync<SectorConcentrationModel>(
                $"/api/analytics/sector-concentration?ids={firstId},{secondId},{thirdId}&limit=50",
                Options);

            Assert.NotNull(concentration);
            Assert.Equal(3, concentration!.CohortSize);
            Assert.Equal(50m, concentration.LimitPercent);
            Assert.Equal(1, concentration.BreachCount);
            Assert.Contains("Equal weight", concentration.WeightBasis, StringComparison.Ordinal);
            Assert.Empty(concentration.MissingOpportunityIds);

            var sector = concentration.Sectors.Single(slice => slice.Sector == "Technology");
            Assert.True(sector.IsClassified);
            Assert.Equal(2, sector.Members);
            Assert.Equal(66.6667m, sector.WeightPercent);
            Assert.True(sector.ExceedsLimit);

            var other = concentration.Sectors.Single(slice => slice.Sector == "Energy");
            Assert.Equal(33.3333m, other.WeightPercent);
            Assert.False(other.ExceedsLimit);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, technologyOne);
            await CanonicalSeed.DeleteAsync(_factory, technologyTwo);
            await CanonicalSeed.DeleteAsync(_factory, energy);
        }
    }

    [Fact]
    public async Task AMemberWithNoRecordedSectorIsGroupedAsUnclassified()
    {
        var technologyOne = CanonicalSeed.NewSymbol();
        var technologyTwo = CanonicalSeed.NewSymbol();
        var unclassified = CanonicalSeed.NewSymbol();

        try
        {
            var closes = Enumerable.Range(0, 5).Select(index => 100m + index).ToArray();
            var firstId = await CreateWithHistoryAsync(technologyOne, closes, sector: "Technology");
            var secondId = await CreateWithHistoryAsync(technologyTwo, closes, sector: "Technology");

            // No profile payload is ingested for this one, so its recorded sector is blank.
            var thirdId = await CreateWithHistoryAsync(unclassified, closes);

            using var client = await PortfolioManagerAsync();

            var concentration = await client.GetFromJsonAsync<SectorConcentrationModel>(
                $"/api/analytics/sector-concentration?ids={firstId},{secondId},{thirdId}",
                Options);

            Assert.NotNull(concentration);

            var group = concentration!.Sectors.Single(slice => slice.Sector == SectorConcentrationCalculator.UnclassifiedSector);
            Assert.False(group.IsClassified);
            Assert.Equal(1, group.Members);
            Assert.Equal(33.3333m, group.WeightPercent);

            // Nothing was dropped: every member is in exactly one slice.
            Assert.Equal(concentration.CohortSize, concentration.Sectors.Sum(slice => slice.Members));
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, technologyOne);
            await CanonicalSeed.DeleteAsync(_factory, technologyTwo);
            await CanonicalSeed.DeleteAsync(_factory, unclassified);
        }
    }

    [Fact]
    public async Task TheExposureRouteSumsTheRecordedGreeksTimesTheRecordedOpenInterest()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.AddOptionContractsAsync(
                _factory,
                opportunityId,
                CanonicalSeed.Option("C1", "Call", openInterest: 10, delta: 0.5m),
                CanonicalSeed.Option("C2", "Call", openInterest: 30, delta: 0.4m),
                CanonicalSeed.Option("P1", "Put", openInterest: 20, delta: -0.3m));

            using var client = await PortfolioManagerAsync();

            var response = await client.GetAsync($"/api/opportunities/{opportunityId}/option-exposure");
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

            var exposure = JsonSerializer.Deserialize<OptionExposureModel>(body, Options);

            Assert.NotNull(exposure);
            Assert.Equal(3, exposure!.ContractsRecorded);
            Assert.Equal(60L, exposure.TotalOpenInterest);
            Assert.Equal(17m, exposure.Calls.DeltaExposure);
            Assert.Equal(-6m, exposure.Puts.DeltaExposure);
            Assert.Equal(0, exposure.Unclassified.Contracts);
            Assert.Contains("not a portfolio exposure", exposure.Basis, StringComparison.Ordinal);
            Assert.Null(exposure.Note);
            Assert.Equal(64, exposure.EvidenceFingerprint.Length);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnEmptyChainIsANamedAbsenceRatherThanZeroExposure()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var client = await PortfolioManagerAsync();

            var exposure = await client.GetFromJsonAsync<OptionExposureModel>(
                $"/api/opportunities/{opportunityId}/option-exposure",
                Options);

            Assert.NotNull(exposure);
            Assert.Equal(0, exposure!.ContractsRecorded);
            Assert.Equal(0L, exposure.TotalOpenInterest);
            Assert.Equal(OptionChainExposureCalculator.NoContractsNote, exposure.Note);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private async Task<Guid> CreateWithHistoryAsync(
        string symbol,
        decimal[] closes,
        string? sector = null)
    {
        var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

        if (sector is not null)
        {
            var profile = await CanonicalSeed.IngestTickerProfileAsync(_factory, opportunityId, symbol, sector);
            Assert.True(profile.CanonicalRowsUpdated > 0 || profile.FactsRecorded > 0);
        }

        await CanonicalSeed.IngestBarsAsync(
            _factory,
            opportunityId,
            symbol,
            closes,
            firstSession: new DateTimeOffset(2025, 12, 1, 0, 0, 0, TimeSpan.Zero));

        return opportunityId;
    }

    private Task<HttpClient> PortfolioManagerAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }

    [Fact]
    public async Task TheMatrixIsReproducibleAcrossReads()
    {
        // WAVE-5.2 (WI-0303): the trigger is "a correlation read that must be reproducible". The same recorded bars must
        // answer the same coefficients and the same evidence fingerprint on every read — the platform's arithmetic, with no
        // clock and no client in the loop (DEC-107).
        var first = CanonicalSeed.NewSymbol();
        var second = CanonicalSeed.NewSymbol();

        try
        {
            var closes = Enumerable.Range(0, 25).Select(index => 100m + (index % 6) * 2m).ToArray();
            var firstId = await CreateWithHistoryAsync(first, closes);
            var secondId = await CreateWithHistoryAsync(second, closes.Select(close => close + 10m).ToArray());

            using var client = await PortfolioManagerAsync();
            var uri = $"/api/analytics/correlation?ids={firstId},{secondId}";

            var one = await client.GetFromJsonAsync<CorrelationMatrixModel>(uri, Options);
            var two = await client.GetFromJsonAsync<CorrelationMatrixModel>(uri, Options);

            Assert.NotNull(one);
            Assert.NotNull(two);
            Assert.Equal(one!.EvidenceFingerprint, two!.EvidenceFingerprint);
            Assert.Equal(one.Members, two.Members);
            Assert.Equal(one.Pairs.Count, two.Pairs.Count);

            var onePair = Assert.Single(one.Pairs);
            var twoPair = Assert.Single(two.Pairs);

            Assert.Equal(onePair.Coefficient, twoPair.Coefficient);
            Assert.Equal(onePair.EvidenceFingerprint, twoPair.EvidenceFingerprint);
            Assert.Equal(onePair.SessionsUsed, twoPair.SessionsUsed);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, first);
            await CanonicalSeed.DeleteAsync(_factory, second);
        }
    }
}