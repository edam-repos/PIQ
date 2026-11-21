using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PIQ.Application.Analytics;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves WI-0081 against the real system of record: an expectation can be recorded through the API, the governance
/// engine then reads it, a repeat of an unresolved expectation writes nothing, and the capability guard puts the act
/// where it belongs — recording the yardstick the thesis will be measured against is a thesis-level change.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ExpectationSubmissionTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public ExpectationSubmissionTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ASubmittedExpectation_IsRecordedAndThenGoverned()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var manager = await Manager();

            var first = await manager.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/expectations",
                new ExpectationSubmissionRequest("  Revenue  ", 110m),
                Options);

            Assert.Equal(HttpStatusCode.Created, first.StatusCode);

            var recorded = await first.Content.ReadFromJsonAsync<ExpectationFactModel>(Options);
            Assert.NotNull(recorded);
            Assert.Equal("Revenue", recorded!.ExpectationType);
            Assert.Equal(110m, recorded.ExpectedValue);
            Assert.Equal("Open", recorded.Status);
            Assert.Equal(0m, recorded.ActualValue);

            // A second, different value for the same measure: two expectations, and the governance anchor is their
            // mean — which is exactly why a duplicate must not be recorded.
            var second = await manager.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/expectations",
                new ExpectationSubmissionRequest("Revenue", 130m),
                Options);

            Assert.Equal(HttpStatusCode.Created, second.StatusCode);

            var state = await manager.GetFromJsonAsync<ExpectationGovernanceStateModel>(
                $"/api/opportunities/{opportunityId}/expectations",
                Options);

            Assert.NotNull(state);
            Assert.Equal(2, state!.Expectations.Count);

            var preview = await manager.GetFromJsonAsync<ExpectationScenarioModel>(
                $"/api/opportunities/{opportunityId}/expectations/scenarios",
                Options);

            Assert.NotNull(preview);
            Assert.True(preview!.IsAssessable);
            Assert.Equal("Revenue", preview.ExpectationType);
            Assert.Equal(120m, preview.Anchor);

            // A recorded assessment names the measure it analysed, so a reader can tell what the row is about
            // without parsing its rationale (WI-0083).
            var assessed = await manager.PostAsync(
                $"/api/opportunities/{opportunityId}/expectations/assessments",
                content: null);
            var assessment = await assessed.Content.ReadFromJsonAsync<ExpectationAssessmentModel>(Options);

            Assert.Equal(HttpStatusCode.OK, assessed.StatusCode);
            Assert.NotNull(assessment);
            Assert.Equal("Revenue", assessment!.ExpectationType);
            Assert.Equal(120m, assessment.Anchor);

            var reloaded = await manager.GetFromJsonAsync<ExpectationGovernanceStateModel>(
                $"/api/opportunities/{opportunityId}/expectations",
                Options);

            Assert.Equal("Revenue", reloaded!.LatestAssessment!.ExpectationType);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task RepeatingAnUnresolvedExpectation_WritesNothingAndAnswersWithTheRecordedRow()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var manager = await Manager();

            var first = await manager.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/expectations",
                new ExpectationSubmissionRequest("Revenue", 110m),
                Options);
            var firstModel = await first.Content.ReadFromJsonAsync<ExpectationFactModel>(Options);

            var repeat = await manager.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/expectations",
                new ExpectationSubmissionRequest("revenue", 110m),
                Options);

            // A repeat is a state of the record that already exists, not an error and not a second row.
            Assert.Equal(HttpStatusCode.OK, repeat.StatusCode);

            var repeatModel = await repeat.Content.ReadFromJsonAsync<ExpectationFactModel>(Options);
            Assert.Equal(firstModel!.CreatedDate, repeatModel!.CreatedDate);

            var state = await manager.GetFromJsonAsync<ExpectationGovernanceStateModel>(
                $"/api/opportunities/{opportunityId}/expectations",
                Options);

            Assert.NotNull(state);
            Assert.Single(state!.Expectations);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task RecordingAnExpectation_NeedsTheThesisModifyCapability()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            // The analyst may read the record but not set the yardstick it will be measured against.
            using var analyst = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.AnalystUserName,
                PiqWebApplicationFactory.AnalystPassword);

            var refused = await analyst.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/expectations",
                new ExpectationSubmissionRequest("Revenue", 110m),
                Options);

            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

            var read = await analyst.GetAsync($"/api/opportunities/{opportunityId}/expectations");
            Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AMalformedOrMisplacedSubmission_IsRefusedWithItsReason()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var manager = await Manager();

            var blankType = await manager.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/expectations",
                new ExpectationSubmissionRequest("   ", 110m),
                Options);

            Assert.Equal(HttpStatusCode.BadRequest, blankType.StatusCode);

            var unknown = await manager.PostAsJsonAsync(
                $"/api/opportunities/{Guid.NewGuid()}/expectations",
                new ExpectationSubmissionRequest("Revenue", 110m),
                Options);

            Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private Task<HttpClient> Manager() =>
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
}
