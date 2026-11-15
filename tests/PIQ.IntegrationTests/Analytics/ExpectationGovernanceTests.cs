using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves WI-0026 against the real system of record: an opportunity with no expectation previews as not assessable
/// and still records that fact as an assessment without touching the stored metrics; expectations recorded against
/// the opportunity produce the hand-checkable bull, base and bear values, and the assessment that stores them is
/// readable from the state route; an unknown opportunity is a <c>404</c> on every route; and two assessments taken
/// from unchanged evidence carry the same fingerprint.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ExpectationGovernanceTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public ExpectationGovernanceTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task PreviewWithoutExpectations_IsNotAssessable_AndAssessingRecordsThatFactWithoutTouchingTheMetrics()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            using var client = await Analyst();

            var previewResponse = await client.GetAsync(
                $"/api/opportunities/{opportunityId}/expectations/scenarios");
            var preview = await previewResponse.Content.ReadFromJsonAsync<ExpectationScenarioModel>(Options);

            Assert.Equal(HttpStatusCode.OK, previewResponse.StatusCode);
            Assert.NotNull(preview);
            Assert.False(preview!.IsAssessable);
            Assert.Equal(string.Empty, preview.ExpectationType);
            Assert.Equal(0m, preview.Anchor);
            Assert.Equal(0m, preview.Dispersion);
            Assert.Null(preview.Bear);
            Assert.Null(preview.Base);
            Assert.Null(preview.Bull);
            Assert.Null(preview.RealisedVariancePercent);
            Assert.Equal(0, preview.ExpectationCount);
            Assert.Equal(0, preview.ResolvedCount);
            Assert.Empty(preview.Evidence);

            var metricsBefore = await ReadStoredMetricsAsync(opportunityId);

            var assessment = await AssessAsync(client, opportunityId);

            // The record cannot be scored, and the platform says so with an assessment rather than with numbers.
            Assert.False(assessment.IsAssessable);
            Assert.Equal(0m, assessment.Anchor);
            Assert.Equal(0m, assessment.Dispersion);
            Assert.Null(assessment.Bear);
            Assert.Null(assessment.Base);
            Assert.Null(assessment.Bull);
            Assert.Null(assessment.RealisedVariancePercent);
            Assert.Equal(0, assessment.ExpectationCount);
            Assert.Equal(0, assessment.ResolvedCount);
            Assert.Equal(64, assessment.EvidenceFingerprint.Length);
            Assert.Contains("not assessable", assessment.Rationale, StringComparison.OrdinalIgnoreCase);

            // Deriving scenarios is not a composite assessment: the scores stored on the aggregate must not move.
            Assert.Equal(metricsBefore, await ReadStoredMetricsAsync(opportunityId));

            var state = await GetStateAsync(client, opportunityId);

            Assert.Equal(opportunityId, state.OpportunityId);
            Assert.Empty(state.Expectations);
            Assert.Equal(assessment.AssessmentId, state.LatestAssessment?.AssessmentId);
            Assert.Equal(assessment.EvidenceFingerprint, state.LatestAssessment!.EvidenceFingerprint);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task RecordedExpectations_PreviewTheHandComputedScenarios_AndTheAssessmentIsReadableFromTheState()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await AddExpectationsAsync(
                opportunityId,
                Expectation("Revenue", 100m, 0m, "Open", new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
                Expectation("Revenue", 110m, 0m, "Open", new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
                Expectation("Revenue", 120m, 0m, "Open", new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc)));

            using var client = await Analyst();

            var previewResponse = await client.GetAsync(
                $"/api/opportunities/{opportunityId}/expectations/scenarios");
            var preview = await previewResponse.Content.ReadFromJsonAsync<ExpectationScenarioModel>(Options);

            Assert.Equal(HttpStatusCode.OK, previewResponse.StatusCode);
            Assert.NotNull(preview);
            Assert.True(preview!.IsAssessable);
            Assert.Equal("Revenue", preview.ExpectationType);

            // mean(100, 110, 120) = 110, population sigma = sqrt(200/3) = 8.164966 -> 8.16.
            Assert.Equal(110m, preview.Anchor);
            Assert.Equal(8.16m, preview.Dispersion);
            Assert.Equal(3, preview.ExpectationCount);

            // Base 110, bull 110 + 2 sigma = 126.32, bear 110 - 2 sigma = 93.68; every band is +/- 0.5 sigma = 4.08.
            Assert.NotNull(preview.Base);
            Assert.Equal(110m, preview.Base!.Value);
            Assert.Equal(105.92m, preview.Base.LowerBound);
            Assert.Equal(114.08m, preview.Base.UpperBound);

            Assert.NotNull(preview.Bull);
            Assert.Equal(126.32m, preview.Bull!.Value);
            Assert.Equal(122.24m, preview.Bull.LowerBound);
            Assert.Equal(130.4m, preview.Bull.UpperBound);

            Assert.NotNull(preview.Bear);
            Assert.Equal(93.68m, preview.Bear!.Value);
            Assert.Equal(89.6m, preview.Bear.LowerBound);
            Assert.Equal(97.76m, preview.Bear.UpperBound);
            Assert.Equal(6, preview.Evidence.Count);

            var assessment = await AssessAsync(client, opportunityId);

            Assert.True(assessment.IsAssessable);
            Assert.Equal(preview.EvidenceFingerprint, assessment.EvidenceFingerprint);
            Assert.Equal(110m, assessment.Anchor);
            Assert.Equal(8.16m, assessment.Dispersion);
            Assert.Equal(93.68m, assessment.Bear!.Value);
            Assert.Equal(110m, assessment.Base!.Value);
            Assert.Equal(126.32m, assessment.Bull!.Value);
            Assert.Equal(3, assessment.ExpectationCount);
            Assert.Equal(0, assessment.ResolvedCount);
            Assert.Null(assessment.RealisedVariancePercent);

            // The stored assessment is what the state route reports back, with the expectation facts that produced it.
            var state = await GetStateAsync(client, opportunityId);

            Assert.Equal(3, state.Expectations.Count);
            Assert.Equal("Revenue", state.Expectations[0].ExpectationType);
            Assert.Equal(100m, state.Expectations[0].ExpectedValue);
            Assert.NotNull(state.LatestAssessment);
            Assert.Equal(assessment.AssessmentId, state.LatestAssessment!.AssessmentId);
            Assert.Equal(assessment.Base, state.LatestAssessment.Base);
            Assert.Equal(assessment.Bull, state.LatestAssessment.Bull);
            Assert.Equal(assessment.Bear, state.LatestAssessment.Bear);
            Assert.Equal(assessment.EvidenceFingerprint, state.LatestAssessment.EvidenceFingerprint);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnOpportunityThatDoesNotExist_ReportsNotFoundOnEveryRoute()
    {
        using var client = await Analyst();
        var unknown = Guid.NewGuid();

        var state = await client.GetAsync($"/api/opportunities/{unknown}/expectations");
        var preview = await client.GetAsync($"/api/opportunities/{unknown}/expectations/scenarios");
        var assessed = await client.PostAsync(
            $"/api/opportunities/{unknown}/expectations/assessments",
            content: null);

        Assert.Equal(HttpStatusCode.NotFound, state.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, preview.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, assessed.StatusCode);
    }

    [Fact]
    public async Task TwoAssessmentsFromUnchangedEvidence_ProduceTheSameFingerprint()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await AddExpectationsAsync(
                opportunityId,
                Expectation("PriceTarget", 200m, 0m, "Open", new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
                Expectation("PriceTarget", 220m, 0m, "Open", new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc)));

            using var client = await Analyst();

            var first = await AssessAsync(client, opportunityId);
            var second = await AssessAsync(client, opportunityId);

            Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);
            Assert.Equal(first.Anchor, second.Anchor);
            Assert.Equal(first.Bull, second.Bull);
            Assert.NotEqual(first.AssessmentId, second.AssessmentId);

            var state = await GetStateAsync(client, opportunityId);

            Assert.Equal(second.AssessmentId, state.LatestAssessment?.AssessmentId);
            Assert.Equal(second.EvidenceFingerprint, state.LatestAssessment!.EvidenceFingerprint);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private Task<HttpClient> Analyst() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

    private static async Task<ExpectationAssessmentModel> AssessAsync(HttpClient client, Guid opportunityId)
    {
        var response = await client.PostAsync(
            $"/api/opportunities/{opportunityId}/expectations/assessments",
            content: null);
        response.EnsureSuccessStatusCode();

        var assessment = await response.Content.ReadFromJsonAsync<ExpectationAssessmentModel>(Options);
        Assert.NotNull(assessment);

        return assessment!;
    }

    private static async Task<ExpectationGovernanceStateModel> GetStateAsync(HttpClient client, Guid opportunityId)
    {
        var state = await client.GetFromJsonAsync<ExpectationGovernanceStateModel>(
            $"/api/opportunities/{opportunityId}/expectations",
            Options);

        Assert.NotNull(state);

        return state!;
    }

    /// <summary>
    /// Appends expectation rows to an opportunity. The expectation table carries a shadow opportunity key and no
    /// navigation on the aggregate, so the link is set on the entry — the same trap the financial fixtures document.
    /// </summary>
    private async Task AddExpectationsAsync(Guid opportunityId, params ExpectationRecord[] records)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        foreach (var record in records)
        {
            db.ExpectationRecords.Add(record);
            db.Entry(record).Property("OpportunityId").CurrentValue = opportunityId;
        }

        await db.SaveChangesAsync(CancellationToken.None);
    }

    /// <summary>Reads every score stored on the opportunity's metrics row, to prove none of them moved.</summary>
    private async Task<decimal[]> ReadStoredMetricsAsync(Guid opportunityId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var opportunity = await db.Opportunities
            .AsNoTracking()
            .FirstAsync(candidate => candidate.OpportunityId == opportunityId, CancellationToken.None);
        var metrics = opportunity.Metrics;

        return
        [
            metrics.OpportunityScore,
            metrics.RiskScore,
            metrics.ConfidenceScore,
            metrics.PredictabilityScore,
            metrics.ThesisHealthScore,
            metrics.KnowledgeCompletenessScore,
            metrics.EventSensitivityScore,
            metrics.PortfolioImpactScore,
        ];
    }

    private static ExpectationRecord Expectation(
        string expectationType,
        decimal expectedValue,
        decimal actualValue,
        string status,
        DateTime createdDate) =>
        new()
        {
            CreatedDate = createdDate,
            ExpectationType = expectationType,
            ExpectedValue = expectedValue,
            ActualValue = actualValue,
            Variance = actualValue - expectedValue,
            Status = status,
        };

    private static JsonSerializerOptions CreateOptions()
    {
        // The host serializes enums as their names (Program.cs adds JsonStringEnumConverter), so the client reads them
        // the same way rather than assuming the numeric default.
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}
