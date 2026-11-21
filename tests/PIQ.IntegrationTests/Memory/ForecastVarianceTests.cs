using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Memory;

/// <summary>
/// Proves <c>WI-0034</c> end to end: an expectation recorded through the API, the outcome recorded against it, the variance
/// engine reading both and reporting the arithmetic, and the calibration it produces landing in the Digital Investment
/// Memory as a searchable learning log — with nothing ever rewriting the recorded score.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ForecastVarianceTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence, search and analytics wiring.</param>
    public ForecastVarianceTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ARecordedExpectationAndItsOutcomeProduceAVarianceAnalysisAndALearningLog()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var manager = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            // 110 expected, 104 realised: the variance and the status are derived by the platform (WI-0089, DEC-054).
            var expectation = await RecordExpectationAsync(manager, opportunityId, "Revenue", 110m);
            await RecordOutcomeAsync(manager, opportunityId, expectation, 104m);

            var analysed = await manager.GetAsync($"/api/opportunities/{opportunityId}/forecast-variance");

            Assert.Equal(HttpStatusCode.OK, analysed.StatusCode);

            using var analysis = JsonDocument.Parse(await analysed.Content.ReadAsStringAsync());
            var body = analysis.RootElement.GetProperty("analysis");

            Assert.True(body.GetProperty("isAssessable").GetBoolean());
            Assert.Equal(1, body.GetProperty("measuredCount").GetInt32());
            Assert.Equal(5.45m, body.GetProperty("meanAbsoluteErrorPercent").GetDecimal());
            Assert.Equal(-5.45m, body.GetProperty("meanVariancePercent").GetDecimal());
            Assert.Equal(94.55m, body.GetProperty("realisedAccuracyPercent").GetDecimal());
            Assert.Equal(94.55m, body.GetProperty("suggestedConfidence").GetDecimal());

            // The calibration is a new recorded fact in the memory, not an edit of the confidence that was assessed.
            var calibrated = await manager.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/forecast-variance/calibration",
                new { });

            Assert.Equal(HttpStatusCode.Created, calibrated.StatusCode);

            using var calibration = JsonDocument.Parse(await calibrated.Content.ReadAsStringAsync());
            var memoryRecordId = calibration.RootElement.GetProperty("memoryRecordId").GetGuid();

            Assert.NotEqual(Guid.Empty, memoryRecordId);
            Assert.True(calibration.RootElement.GetProperty("isRecorded").GetBoolean());

            // And the learning log is searchable through the memory, which is what "institutional learning" means.
            var search = await manager.GetAsync($"/api/memory/search?q={Uri.EscapeDataString("Forecast variance")}&take=10");

            Assert.Equal(HttpStatusCode.OK, search.StatusCode);

            using var hits = JsonDocument.Parse(await search.Content.ReadAsStringAsync());
            var results = hits.RootElement.GetProperty("results");

            Assert.Contains(
                results.EnumerateArray(),
                hit => hit.GetProperty("referenceId").GetGuid() == memoryRecordId &&
                       hit.GetProperty("source").GetString() == "MemoryRecord");
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task NothingToJudgeAnswers409AndAnUnauthenticatedCallerIsRefused()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var manager = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            // No expectation has been recorded for this opportunity, so there is no forecast to judge — and recording
            // "we cannot tell yet" would fill the memory with non-lessons.
            var refused = await manager.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/forecast-variance/calibration",
                new { });

            Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);

            using var refusal = JsonDocument.Parse(await refused.Content.ReadAsStringAsync());

            Assert.Contains(
                "no expectation has been recorded",
                refusal.RootElement.GetProperty("reason").GetString()!,
                StringComparison.Ordinal);

            var anonymous = await _factory.CreateClient()
                .PostAsJsonAsync($"/api/opportunities/{opportunityId}/forecast-variance/calibration", new { });

            Assert.Contains(
                anonymous.StatusCode,
                new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });

            var unknown = await manager.GetAsync($"/api/opportunities/{Guid.NewGuid()}/forecast-variance");

            Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private static async Task<Guid> RecordExpectationAsync(
        HttpClient client,
        Guid opportunityId,
        string measure,
        decimal expectedValue)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/opportunities/{opportunityId}/expectations",
            new { expectationType = measure, expectedValue });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var recorded = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return recorded.RootElement.GetProperty("expectationId").GetGuid();
    }

    private static async Task RecordOutcomeAsync(
        HttpClient client,
        Guid opportunityId,
        Guid expectationId,
        decimal actualValue)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/opportunities/{opportunityId}/expectations/{expectationId}/outcome",
            new { actualValue });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
