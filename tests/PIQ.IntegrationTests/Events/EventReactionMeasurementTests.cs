using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Events;

/// <summary>
/// Proves WI-0085 end to end: an ingested filing that records no measured movement still moves the scores, because the
/// platform measures the reaction from the sessions it already holds — and the movement is large enough to notify.
/// </summary>
/// <remarks>
/// Nothing in this suite writes an impact: the event is recorded the way the SEC reader records one (`Unclassified`,
/// no impacts) and the only numbers the pipeline reads are the ingested bars. That is the difference between this
/// suite and `EventRecalibrationTests`, which records impacts directly to pin the arithmetic above the measurement.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class EventReactionMeasurementTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    /// <summary>First session of the ingested history, well clear of the two bars the fixture seeds.</summary>
    private static readonly DateTimeOffset FirstSession = new(2026, 1, 5, 0, 0, 0, TimeSpan.Zero);

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public EventReactionMeasurementTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task AnUnclassifiedEvent_WhoseReactionWasMeasured_RecalibratesAndRaisesANotification()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            // Seventy quiet sessions, then a ten percent fall across the five sessions after the event date. The
            // baseline the measurement reads is the last sixty quiet sessions, so its drift is zero and the whole
            // move is abnormal.
            var closes = Enumerable.Repeat(100m, 70)
                .Concat([100m, 95m, 92m, 90m, 90m])
                .ToArray();

            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, closes, FirstSession);

            var eventDate = FirstSession.AddDays(70).UtcDateTime;
            var eventId = await RecordUnclassifiedFilingAsync(opportunityId, eventDate);

            using var client = await Analyst();

            var response = await client.PostAsync($"/api/events/{eventId}/recalibrate", content: null);
            var body = await response.Content.ReadAsStringAsync();

            Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

            var recalibration = JsonSerializer.Deserialize<EventRecalibrationModel>(body, Options);

            Assert.NotNull(recalibration);

            // Minus ten percent of abnormal return is twenty points per axis, which is magnitude eighty of the hundred
            // point scale: a strong negative at four fifths of a material band short of nothing.
            Assert.Equal(80m, recalibration!.Magnitude);
            Assert.Equal(EventImpactClassification.StrongNegative, recalibration.Classification);
            Assert.True(recalibration.RequiresNotification);
            Assert.Equal(-20m, recalibration.OpportunityAdjustment);
            Assert.Equal(20m, recalibration.RiskAdjustment);
            Assert.Equal(-20m, recalibration.ConfidenceAdjustment);

            // The row explains where its magnitude came from, because it was measured and not recorded.
            Assert.Contains("measured rather than recorded", recalibration.Rationale, StringComparison.Ordinal);
            Assert.Contains("abnormal move is -10", recalibration.Rationale, StringComparison.Ordinal);

            var unread = await client.GetFromJsonAsync<List<UserNotificationModel>>(
                "/api/notifications?unreadOnly=true&take=200",
                Options);

            Assert.NotNull(unread);
            var raised = Assert.Single(unread!, row => row.RecalibrationId == recalibration.RecalibrationId);
            Assert.Equal(NotificationSeverity.Critical, raised.Severity);
            Assert.False(raised.IsRead);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnEventWithNoRecordedReactionAndNoSessionsAfterIt_RecordsWhyItMovedNothing()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            // The event is dated after the last ingested session, so the market's reaction has not been observed yet.
            var closes = Enumerable.Repeat(100m, 40).ToArray();
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, closes, FirstSession);

            var eventDate = FirstSession.AddDays(90).UtcDateTime;
            var eventId = await RecordUnclassifiedFilingAsync(opportunityId, eventDate);

            using var client = await Analyst();

            var recalibration = await (await client.PostAsync($"/api/events/{eventId}/recalibrate", content: null))
                .Content
                .ReadFromJsonAsync<EventRecalibrationModel>(Options);

            Assert.NotNull(recalibration);
            Assert.Equal(0m, recalibration!.Magnitude);
            Assert.Equal(EventImpactClassification.Neutral, recalibration.Classification);
            Assert.False(recalibration.RequiresNotification);
            Assert.Equal(0m, recalibration.OpportunityAdjustment);

            // "Nothing moved" is reported together with the reason it could not move: silence is not an assessment.
            Assert.Contains("could not be measured", recalibration.Rationale, StringComparison.Ordinal);
            Assert.Contains("no session is recorded on or after", recalibration.Rationale, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    /// <summary>
    /// Records a filing exactly as the SEC reader records one: classified <c>Unclassified</c> with no measured impact.
    /// Filings arrive through ingestion in production; this suite writes the row directly because the payload reader
    /// needs a live submissions index, and the point under test is what the pipeline does with such a row.
    /// </summary>
    private async Task<Guid> RecordUnclassifiedFilingAsync(Guid opportunityId, DateTime eventDate)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var recorded = new CorporateEvent
        {
            EventDate = eventDate,
            EventType = "Filing",
            Title = "8-K filed " + eventDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            Summary = "SEC EDGAR filing 8-K received; the connector records no measured movement with a filing.",
            ImpactClassification = "Unclassified",
        };

        var eventId = Guid.NewGuid();

        db.CorporateEvents.Add(recorded);
        db.Entry(recorded).Property<Guid>("Id").CurrentValue = eventId;
        db.Entry(recorded).Property<Guid>("OpportunityId").CurrentValue = opportunityId;

        await db.SaveChangesAsync(CancellationToken.None);

        return eventId;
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
