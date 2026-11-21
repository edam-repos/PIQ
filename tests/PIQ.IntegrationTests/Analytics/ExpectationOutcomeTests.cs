using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PIQ.Application.Analytics;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves WI-0089 end to end: an expectation submitted through the API can be resolved through the API, the governance
/// analysis then reports the outcome instead of an empty record, a retry is harmless, and a different outcome is
/// refused rather than silently replacing what happened.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ExpectationOutcomeTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public ExpectationOutcomeTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ARecordedOutcome_ResolvesTheExpectationAndTheGovernanceReportsIt()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var manager = await Manager();

            var expectation = await SubmitAsync(manager, opportunityId, "Revenue", 110m);

            // Nothing is resolved yet: the governance analysis reports two expectations and none of them with an
            // outcome, which is the state the platform could only reach from a fixture until now.
            var before = await StateAsync(manager, opportunityId);
            Assert.Single(before!.Expectations);
            Assert.Equal(0m, before.Expectations[0].ActualValue);

            var response = await manager.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/expectations/{expectation.ExpectationId}/outcome",
                new ExpectationOutcomeRequest(104m),
                Options);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var resolved = await response.Content.ReadFromJsonAsync<ExpectationFactModel>(Options);

            Assert.NotNull(resolved);
            Assert.Equal(104m, resolved!.ActualValue);
            Assert.Equal(-6m, resolved.Variance);
            Assert.Equal("Missed", resolved.Status);

            // The analysis now has something to govern: one expectation, resolved, with the realised variance of a
            // six-point miss against a 110 base.
            var preview = await manager.GetFromJsonAsync<ExpectationScenarioModel>(
                $"/api/opportunities/{opportunityId}/expectations/scenarios",
                Options);

            Assert.NotNull(preview);
            Assert.Equal(1, preview!.ResolvedCount);
            Assert.Equal(100m, preview.ResolvedSharePercent);
            Assert.NotNull(preview.RealisedVariancePercent);
            Assert.Equal(-5.45m, preview.RealisedVariancePercent!.Value);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task RepeatingTheSameOutcome_WritesNothingAndADifferentOneIsRefused()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var manager = await Manager();

            var expectation = await SubmitAsync(manager, opportunityId, "Revenue", 110m);
            var path = $"/api/opportunities/{opportunityId}/expectations/{expectation.ExpectationId}/outcome";

            await manager.PostAsJsonAsync(path, new ExpectationOutcomeRequest(104m), Options);

            // A retry of the same number is a no-op, not an error.
            var repeat = await manager.PostAsJsonAsync(path, new ExpectationOutcomeRequest(104m), Options);
            Assert.Equal(HttpStatusCode.OK, repeat.StatusCode);

            // A different number would replace what happened, and there is no correction trail to write it into.
            var conflicting = await manager.PostAsJsonAsync(path, new ExpectationOutcomeRequest(120m), Options);
            Assert.Equal(HttpStatusCode.Conflict, conflicting.StatusCode);

            var state = await StateAsync(manager, opportunityId);
            Assert.Equal(104m, state!.Expectations[0].ActualValue);
            Assert.Equal("Missed", state.Expectations[0].Status);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AResolvedExpectation_CanBeExpectedAgainForTheNextCycle()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var manager = await Manager();

            var first = await SubmitAsync(manager, opportunityId, "Revenue", 110m);

            await manager.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/expectations/{first.ExpectationId}/outcome",
                new ExpectationOutcomeRequest(104m),
                Options);

            // The same measure at the same value is a new cycle now that the earlier row is resolved, so the duplicate
            // rule must let it through — otherwise a repeated miss could never be recorded.
            var again = await manager.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/expectations",
                new ExpectationSubmissionRequest("Revenue", 110m),
                Options);

            Assert.Equal(HttpStatusCode.Created, again.StatusCode);

            var state = await StateAsync(manager, opportunityId);
            Assert.Equal(2, state!.Expectations.Count);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnUnknownOutcomeTarget_AndAnUnauthorisedCaller_AreRefused()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var manager = await Manager();
            var expectation = await SubmitAsync(manager, opportunityId, "Revenue", 110m);

            var unknown = await manager.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/expectations/{Guid.NewGuid()}/outcome",
                new ExpectationOutcomeRequest(104m),
                Options);

            Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);

            using var analyst = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.AnalystUserName,
                PiqWebApplicationFactory.AnalystPassword);

            var refused = await analyst.PostAsJsonAsync(
                $"/api/opportunities/{opportunityId}/expectations/{expectation.ExpectationId}/outcome",
                new ExpectationOutcomeRequest(104m),
                Options);

            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private static async Task<ExpectationFactModel> SubmitAsync(
        HttpClient client,
        Guid opportunityId,
        string expectationType,
        decimal expectedValue)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/opportunities/{opportunityId}/expectations",
            new ExpectationSubmissionRequest(expectationType, expectedValue),
            Options);

        response.EnsureSuccessStatusCode();

        var model = await response.Content.ReadFromJsonAsync<ExpectationFactModel>(Options);

        return model ?? throw new InvalidOperationException("the submission returned no expectation");
    }

    private static async Task<ExpectationGovernanceStateModel?> StateAsync(HttpClient client, Guid opportunityId) =>
        await client.GetFromJsonAsync<ExpectationGovernanceStateModel>(
            $"/api/opportunities/{opportunityId}/expectations",
            Options);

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
