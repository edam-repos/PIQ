using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Events;

/// <summary>
/// Proves the industry event route: the row is addressed by the integer identity its table actually has, the pipeline
/// runs, and the recalibration is recorded as immaterial — an industry event carries a classification and no measured
/// movement, so it moves nothing and notifies nobody (WI-0086).
/// </summary>
/// <remarks>
/// The corporate route keeps answering <c>404</c> for an industry event and this route keeps answering <c>404</c> for an
/// unknown identity: a route that guessed which table an identifier belonged to would attach an audit row to the wrong
/// company.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class IndustryEventRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static readonly DateTime EventDate = new(2026, 3, 16, 0, 0, 0, DateTimeKind.Utc);

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public IndustryEventRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task AnIndustryEvent_IsRecalibratedThroughItsOwnRoute_AndMovesNothing()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(
                _factory,
                opportunityId,
                symbol,
                Enumerable.Range(1, 20).Select(index => 100m + index).ToArray());

            var industryEventId = await RecordIndustryEventAsync(opportunityId);

            using var client = await Analyst();

            var response = await client.PostAsync(
                $"/api/events/industry/{industryEventId}/recalibrate",
                content: null);
            var body = await response.Content.ReadAsStringAsync();

            Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

            var recalibration = JsonSerializer.Deserialize<EventRecalibrationModel>(body, Options);

            Assert.NotNull(recalibration);
            Assert.Equal(opportunityId, recalibration!.OpportunityId);

            // No Guid names this row, so the recalibration names its source by category and title instead.
            Assert.Null(recalibration.TriggerEventId);
            Assert.Equal("Regulatory", recalibration.EventType);

            // An industry event records a classification and no measured movement: the recorded "Negative" is kept
            // because a recorded classification is evidence, but with zero magnitude the assessment is immaterial, so
            // the adjustments are zero and no notification is raised — while the recalibration row still exists, so the
            // trail says "assessed, nothing to move" instead of leaving a gap.
            Assert.Equal(0m, recalibration.Magnitude);
            Assert.Equal(EventImpactClassification.Negative, recalibration.Classification);
            Assert.False(recalibration.RequiresNotification);
            Assert.Equal(0m, recalibration.OpportunityAdjustment);
            Assert.Equal(0m, recalibration.RiskAdjustment);
            Assert.Equal(0m, recalibration.ConfidenceAdjustment);

            var unread = await client.GetFromJsonAsync<List<UserNotificationModel>>(
                "/api/notifications?unreadOnly=true&take=200",
                Options);

            Assert.NotNull(unread);
            Assert.DoesNotContain(unread!, row => row.OpportunityId == opportunityId);

            // The corporate route cannot address this row, and this route cannot address an identity that is not there.
            var wrongRoute = await client.PostAsync(
                $"/api/events/{Guid.NewGuid()}/recalibrate?isIndustryEvent=true",
                content: null);
            var unknownIndustry = await client.PostAsync(
                "/api/events/industry/987654/recalibrate",
                content: null);

            Assert.Equal(HttpStatusCode.NotFound, wrongRoute.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, unknownIndustry.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    /// <summary>
    /// Records an industry event on the opportunity's owned collection, the way the FRED reader does: a classification
    /// and no measured movement.
    /// </summary>
    private async Task<int> RecordIndustryEventAsync(Guid opportunityId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var opportunity = await db.Opportunities
            .Include(candidate => candidate.IndustryProfile.IndustryEvents)
            .SingleAsync(candidate => candidate.OpportunityId == opportunityId, CancellationToken.None);

        var recorded = new IndustryEvent
        {
            EventDate = EventDate,
            EventType = "Regulatory",
            Title = "Licensing regime tightened for accelerator exports",
            Summary = "The licensing regime for accelerator exports was tightened.",
            ImpactClassification = EventImpactClassification.Negative,
        };

        opportunity.IndustryProfile.IndustryEvents.Add(recorded);

        await db.SaveChangesAsync(CancellationToken.None);

        return db.Entry(recorded).Property<int>("Id").CurrentValue;
    }

    private Task<HttpClient> Analyst() =>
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
