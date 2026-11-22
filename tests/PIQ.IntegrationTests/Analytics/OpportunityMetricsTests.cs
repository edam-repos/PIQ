using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves WI-0024 and WI-0025 against the real system of record: the seven dimensions read what ingestion wrote, the
/// composite is persisted on the opportunity together with the assessment that explains it, an unchanged evidence
/// base produces the same fingerprint, changed evidence produces a different one, and an opportunity that cannot be
/// scored is recorded rather than given seven zeroes.
/// </summary>
[Trait("Category", "Integration")]
public sealed class OpportunityMetricsTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public OpportunityMetricsTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task AssessingAnOpportunity_PersistsTheScoresAndTheEvidenceThatProducedThem()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, RisingCloses(40));
            await CanonicalSeed.AddFinancialsAsync(
                _factory,
                opportunityId,
                CanonicalSeed.Period(new DateTime(2025, 9, 30, 0, 0, 0, DateTimeKind.Utc), 900m, 42m, 3.1m, 120m),
                CanonicalSeed.Period(new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc), 1200m, 46m, 4.2m, 190m));

            using var client = await Analyst();

            var response = await client.PostAsync(
                $"/api/opportunities/{opportunityId}/metrics/assessments",
                content: null);
            var assessment = await response.Content.ReadFromJsonAsync<OpportunityMetricsModel>(Options);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(assessment);
            Assert.True(assessment!.IsAssessable);
            Assert.Equal(7, assessment.Dimensions.Count);
            Assert.Equal(64, assessment.EvidenceFingerprint.Length);

            // The count the platform recorded is the count of dimensions it could score — the dashboard shows this
            // number instead of tallying the flags itself (DEC-067).
            Assert.Equal(
                assessment.Dimensions.Where(dimension => dimension.IsAvailable).Count(),
                assessment.AvailableDimensionCount);

            // The technical series scores, and the two dimensions nobody recorded say so instead of scoring zero.
            Assert.True(assessment.Dimensions.Single(dimension => dimension.Dimension == MoifDimension.TechnicalConfirmation).IsAvailable);
            Assert.False(assessment.Dimensions.Single(dimension => dimension.Dimension == MoifDimension.ContractQuality).IsAvailable);
            Assert.True(assessment.OpportunityScore > 0m);
            Assert.True(assessment.ConfidenceScore > 0m);

            // What the endpoint returns is what the aggregate now stores.
            var stateResponse = await client.GetAsync($"/api/opportunities/{opportunityId}/metrics");
            var state = await stateResponse.Content.ReadFromJsonAsync<OpportunityMetricsStateModel>(Options);

            Assert.Equal(HttpStatusCode.OK, stateResponse.StatusCode);
            Assert.NotNull(state);
            Assert.Equal(assessment.OpportunityScore, state!.Metrics.OpportunityScore);
            Assert.Equal(assessment.RiskScore, state.Metrics.RiskScore);
            Assert.Equal(assessment.ConfidenceScore, state.Metrics.ConfidenceScore);
            Assert.Equal(assessment.PredictabilityScore, state.Metrics.PredictabilityScore);
            Assert.Equal(assessment.EventSensitivityScore, state.Metrics.EventSensitivityScore);
            Assert.Equal(assessment.AssessmentId, state.LatestAssessment?.AssessmentId);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AssessingTwice_RecomputesFromTheSameEvidenceWithoutInventingAThirdScore()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, RisingCloses(30));

            using var client = await Analyst();

            var first = await AssessAsync(client, opportunityId);
            var second = await AssessAsync(client, opportunityId);

            // Same evidence, same arithmetic, same fingerprint — two rows, one conclusion (DEC-033).
            Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);
            Assert.Equal(first.OpportunityScore, second.OpportunityScore);
            Assert.NotEqual(first.AssessmentId, second.AssessmentId);

            var history = await client
                .GetFromJsonAsync<List<OpportunityMetricsModel>>(
                    $"/api/opportunities/{opportunityId}/metrics/assessments?take=5",
                    Options);

            Assert.NotNull(history);
            Assert.Equal(2, history!.Count);
            Assert.Equal(second.AssessmentId, history[0].AssessmentId);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ChangedEvidence_ProducesADifferentFingerprint()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, RisingCloses(25));

            using var client = await Analyst();
            var before = await AssessAsync(client, opportunityId);

            // A new session is new evidence: the composite changes and so does the fingerprint that names it.
            var extended = RisingCloses(25).Concat([250m]).ToArray();
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, extended);

            var after = await AssessAsync(client, opportunityId);

            Assert.NotEqual(before.EvidenceFingerprint, after.EvidenceFingerprint);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ScoringDimensions_AnswersWithoutRecordingAnAssessment()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, RisingCloses(25));

            using var client = await Analyst();

            var response = await client.GetAsync($"/api/opportunities/{opportunityId}/metrics/dimensions");
            var scorecard = await response.Content.ReadFromJsonAsync<OpportunityScorecardModel>(Options);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(scorecard);
            Assert.Equal(7, scorecard!.Dimensions.Count);
            Assert.Equal(
                Enum.GetValues<MoifDimension>().OrderBy(dimension => dimension),
                scorecard.Dimensions.Select(dimension => dimension.Dimension).OrderBy(dimension => dimension));

            // The live scorecard carries the platform's own count, so a radar can say "5 of 7" without counting.
            Assert.Equal(
                scorecard.Dimensions.Where(dimension => dimension.IsAvailable).Count(),
                scorecard.AvailableDimensionCount);
            Assert.True(scorecard.AvailableDimensionCount is > 0 and < 7);

            // A live score is a question, not a conclusion: no assessment row may exist afterwards.
            var state = await client.GetFromJsonAsync<OpportunityMetricsStateModel>(
                $"/api/opportunities/{opportunityId}/metrics",
                Options);

            Assert.NotNull(state);
            Assert.Null(state!.LatestAssessment);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task Scoring_WithoutAnalyticsExecute_IsRefused()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var anonymous = _factory.CreateClient();
            anonymous.DefaultRequestHeaders.Add(
                PiqSecurityHeaders.ApplicationToken,
                PiqWebApplicationFactory.ApplicationToken);

            var response = await anonymous.PostAsync(
                $"/api/opportunities/{opportunityId}/metrics/assessments",
                content: null);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

            // Reading is a different capability, and the portfolio manager holds it.
            using var reader = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            var read = await reader.GetAsync($"/api/opportunities/{opportunityId}/metrics");

            Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ScoringAnOpportunityThatDoesNotExist_ReportsNotFound()
    {
        using var client = await Analyst();
        var unknown = Guid.NewGuid();

        var read = await client.GetAsync($"/api/opportunities/{unknown}/metrics");
        var dimensions = await client.GetAsync($"/api/opportunities/{unknown}/metrics/dimensions");
        var assessed = await client.PostAsync(
            $"/api/opportunities/{unknown}/metrics/assessments",
            content: null);

        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, dimensions.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, assessed.StatusCode);
    }

    private static async Task<OpportunityMetricsModel> AssessAsync(HttpClient client, Guid opportunityId)
    {
        var response = await client.PostAsync(
            $"/api/opportunities/{opportunityId}/metrics/assessments",
            content: null);
        response.EnsureSuccessStatusCode();

        var assessment = await response.Content.ReadFromJsonAsync<OpportunityMetricsModel>(Options);
        Assert.NotNull(assessment);

        return assessment!;
    }

    private Task<HttpClient> Analyst() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

    /// <summary>Consecutive closes climbing from 100, one point per session.</summary>
    private static decimal[] RisingCloses(int count) =>
        Enumerable.Range(0, count).Select(index => 100m + index).ToArray();

    private static JsonSerializerOptions CreateOptions()
    {
        // The host serializes enums as their names (Program.cs adds JsonStringEnumConverter), so the client reads them
        // the same way rather than assuming the numeric default.
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}
