using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Application.Thesis;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Events;

/// <summary>
/// Proves WI-0029 end to end against the real system of record: a recorded event resolves to the opportunity it
/// belongs to, its text implicates the thesis assumptions it shares words with, the significance decision is taken from
/// the assessment, the composite scores are recalibrated with the event recorded as their trigger, and a material
/// event leaves a notification a person can read and acknowledge.
/// </summary>
/// <remarks>
/// The events are recorded directly against the opportunity because no connector writes a measured impact yet: the SEC
/// filings reader records every filing as <c>Unclassified</c> with zero movement, which is honest but can never be
/// material. That gap is reported as a <c>PROPOSED</c> discovery rather than papered over by inventing an event the
/// platform could not have ingested.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class EventRecalibrationTests : IClassFixture<PiqWebApplicationFactory>
{
    /// <summary>First assumption of the seeded thesis, which the material event's words implicate.</summary>
    private const string ImpactedAssumptionStatement =
        "Data-centre accelerator shipments keep growing at 20% a year.";

    /// <summary>Second assumption, which shares no significant token with the event and must stay untouched.</summary>
    private const string UntouchedAssumptionStatement =
        "Gross margin expands by at least a point year over year.";

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public EventRecalibrationTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task MaterialNegativeEvent_RecalibratesRecordsTheAuditAndRaisesOneUnreadNotification()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, RisingCloses(30));
            var impactedAssumptionId = await SubmitThesisAsync(opportunityId);

            var eventId = await RecordCorporateEventAsync(
                opportunityId,
                classification: EventImpactClassification.StrongNegative,
                riskImpact: 20m,
                confidenceImpact: -20m,
                expectationImpact: -10m,
                title: "Export licence denied for data-centre accelerators",
                summary: "The regulator refused the export licence for accelerator shipments into the region, " +
                         "capping data-centre revenue.");

            var result = await RecalibrateAsync(eventId);

            Assert.Equal(EventRecalibrationOutcome.Recalibrated, result.Outcome);

            var recalibration = result.Recalibration;
            Assert.NotNull(recalibration);
            Assert.Equal(opportunityId, recalibration!.OpportunityId);
            Assert.Equal(eventId, recalibration.TriggerEventId);
            Assert.Equal(EventImpactClassification.StrongNegative, recalibration.Classification);

            // 20 points of measured movement is 80 % of the 25-point material band.
            Assert.Equal(80m, recalibration.Magnitude);
            Assert.True(recalibration.RequiresNotification);

            // The recalibration applied a quarter of the magnitude to each composite, and the risk score rose.
            Assert.True(recalibration.RiskAdjustment > 0m);
            Assert.Equal(20m, recalibration.RiskAdjustment);
            Assert.Equal(-20m, recalibration.OpportunityAdjustment);
            Assert.Equal(-20m, recalibration.ConfidenceAdjustment);

            // Step 2's evidence: only the assumption that shares words with the event is implicated.
            Assert.Single(recalibration.ImpactedAssumptionIds);
            Assert.Equal(impactedAssumptionId, recalibration.ImpactedAssumptionIds[0]);

            Assert.NotNull(recalibration.AssessmentId);
            Assert.Contains("Notification required", recalibration.Rationale, StringComparison.Ordinal);

            var notification = result.Notification;
            Assert.NotNull(notification);
            Assert.Equal(NotificationSeverity.Critical, notification!.Severity);
            Assert.False(notification.IsRead);
            Assert.Null(notification.ReadAt);
            Assert.Equal(recalibration.RecalibrationId, notification.RecalibrationId);
            Assert.Equal(opportunityId, notification.OpportunityId);
            Assert.Contains("Strong Negative", notification.Message, StringComparison.Ordinal);

            // What the pipeline returned is what was written, and the audit is readable afterwards.
            var history = await GetRecalibrationsAsync(opportunityId);
            Assert.Single(history);
            Assert.Equal(recalibration.RecalibrationId, history[0].RecalibrationId);
            Assert.Equal(-20m, history[0].OpportunityAdjustment);

            var unread = await GetNotificationsAsync(unreadOnly: true);
            var raised = Assert.Single(unread, row => row.OpportunityId == opportunityId);
            Assert.Equal(notification.NotificationId, raised.NotificationId);

            // The recalibration names the composite assessment it produced, and that assessment carries the same
            // points and the event as its trigger — the two halves of the audit cannot disagree.
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

            var assessment = await db.OpportunityMetricAssessments
                .AsNoTracking()
                .SingleAsync(
                    row => row.AssessmentId == recalibration.AssessmentId,
                    CancellationToken.None);

            Assert.Equal(eventId, assessment.TriggerEventId);
            Assert.Equal(20m, assessment.RiskAdjustment);
            Assert.Equal(-20m, assessment.OpportunityAdjustment);
            Assert.Equal(-20m, assessment.ConfidenceAdjustment);
            Assert.Equal(opportunityId, assessment.OpportunityId);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AcknowledgingTheNotification_RecordsTheReadAndClearsItFromTheUnreadList()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, RisingCloses(25));

            var eventId = await RecordCorporateEventAsync(
                opportunityId,
                classification: EventImpactClassification.Negative,
                riskImpact: 15m,
                confidenceImpact: -15m,
                expectationImpact: 0m,
                title: "Pricing pressure reported in the accelerator segment",
                summary: "The segment reported price pressure on accelerator pricing.");

            var result = await RecalibrateAsync(eventId);
            var notification = result.Notification;

            Assert.NotNull(notification);
            Assert.Equal(NotificationSeverity.Attention, notification!.Severity);
            Assert.False(notification.IsRead);

            var acknowledged = await MarkNotificationReadAsync(notification.NotificationId);

            Assert.NotNull(acknowledged);
            Assert.True(acknowledged!.IsRead);
            Assert.NotNull(acknowledged.ReadAt);

            // Acknowledging again keeps the first instant: when the notification was read is the fact.
            var repeated = await MarkNotificationReadAsync(notification.NotificationId);
            Assert.NotNull(repeated);
            Assert.Equal(acknowledged.ReadAt, repeated!.ReadAt);

            var unread = await GetNotificationsAsync(unreadOnly: true);
            Assert.DoesNotContain(unread, row => row.NotificationId == notification.NotificationId);

            var all = await GetNotificationsAsync(unreadOnly: false);
            var recorded = Assert.Single(all, row => row.NotificationId == notification.NotificationId);
            Assert.True(recorded.IsRead);
            Assert.NotNull(recorded.ReadAt);

            // A notification that was never raised is not found rather than silently created.
            Assert.Null(await MarkNotificationReadAsync(Guid.NewGuid()));
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnEventThatIsNotRecorded_ReportsNotFoundAndWritesNothing()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, RisingCloses(20));

            var before = await CountAuditRowsAsync(opportunityId);

            var result = await RecalibrateAsync(Guid.NewGuid());

            Assert.Equal(EventRecalibrationOutcome.NotFound, result.Outcome);
            Assert.Null(result.Recalibration);
            Assert.Null(result.Notification);

            var after = await CountAuditRowsAsync(opportunityId);

            Assert.Equal(before, after);
            Assert.Empty(await GetRecalibrationsAsync(opportunityId));
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task RecalibratingTheSameEventTwice_RecordsTwoRecalibrationsEachLinkingItsOwnAssessment()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, RisingCloses(30));

            var eventId = await RecordCorporateEventAsync(
                opportunityId,
                classification: EventImpactClassification.StrongNegative,
                riskImpact: 20m,
                confidenceImpact: -20m,
                expectationImpact: 0m,
                title: "Recall announced for the accelerator platform",
                summary: "The company recalled accelerator units, delaying accelerator shipments.");

            var first = await RecalibrateAsync(eventId);
            var second = await RecalibrateAsync(eventId);

            Assert.NotNull(first.Recalibration);
            Assert.NotNull(second.Recalibration);
            Assert.NotEqual(first.Recalibration!.RecalibrationId, second.Recalibration!.RecalibrationId);
            Assert.NotEqual(first.Recalibration.AssessmentId, second.Recalibration.AssessmentId);

            var history = await GetRecalibrationsAsync(opportunityId);

            Assert.Equal(2, history.Count);
            Assert.All(history, row => Assert.NotNull(row.AssessmentId));

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

            // Every recalibration links the assessment it produced, and that assessment exists for this opportunity.
            foreach (var row in history)
            {
                var assessment = await db.OpportunityMetricAssessments
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        candidate => candidate.AssessmentId == row.AssessmentId,
                        CancellationToken.None);

                Assert.NotNull(assessment);
                Assert.Equal(opportunityId, assessment!.OpportunityId);
                Assert.Equal(eventId, assessment.TriggerEventId);
            }
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnImmaterialEvent_RecordsAZeroAdjustmentRecalibrationWithoutANotification()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, RisingCloses(20));

            // No measured movement and no recorded classification: the assessment derives Neutral at magnitude 0.
            var eventId = await RecordCorporateEventAsync(
                opportunityId,
                classification: "Unclassified",
                riskImpact: 0m,
                confidenceImpact: 0m,
                expectationImpact: 0m,
                title: "Routine filing received",
                summary: "A routine filing was received with no measured market impact.");

            var result = await RecalibrateAsync(eventId);
            var recalibration = result.Recalibration;

            Assert.Equal(EventRecalibrationOutcome.Recalibrated, result.Outcome);
            Assert.NotNull(recalibration);
            Assert.Equal(EventImpactClassification.Neutral, recalibration!.Classification);
            Assert.Equal(0m, recalibration.Magnitude);
            Assert.False(recalibration.RequiresNotification);
            Assert.Equal(0m, recalibration.OpportunityAdjustment);
            Assert.Equal(0m, recalibration.RiskAdjustment);
            Assert.Equal(0m, recalibration.ConfidenceAdjustment);
            Assert.Null(result.Notification);

            // Assessed and recorded, but nobody was told: the same event, with a decision that it changed nothing.
            Assert.Single(await GetRecalibrationsAsync(opportunityId));
            var notifications = await GetNotificationsAsync(unreadOnly: false);
            Assert.DoesNotContain(notifications, row => row.OpportunityId == opportunityId);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnIndustryEvent_ResolvesThroughItsOwnCollectionAndRecalibrates()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, RisingCloses(20));

            var industryEventId = await RecordIndustryEventAsync(
                opportunityId,
                classification: EventImpactClassification.Negative,
                title: "Licensing regime tightened for accelerator exports",
                summary: "The licensing regime for accelerator exports was tightened.");

            // The two event tables are addressed separately: a Guid never names an industry event, and the corporate
            // lookup must not claim an identifier it does not own.
            var wrongTable = await RecalibrateAsync(Guid.NewGuid(), isIndustryEvent: true);
            Assert.Equal(EventRecalibrationOutcome.NotFound, wrongTable.Outcome);
            Assert.Equal(EventRecalibrationOutcome.NotFound, (await RecalibrateAsync(Guid.NewGuid())).Outcome);

            var result = await RecalibrateIndustryEventAsync(industryEventId);

            Assert.Equal(EventRecalibrationOutcome.Recalibrated, result.Outcome);
            Assert.NotNull(result.Recalibration);
            Assert.Equal(opportunityId, result.Recalibration!.OpportunityId);
            Assert.Equal(EventImpactClassification.Negative, result.Recalibration.Classification);

            // The owned row has no Guid key, so the recalibration names it by category and title instead.
            Assert.Null(result.Recalibration.TriggerEventId);
            Assert.Equal("Regulatory", result.Recalibration.EventType);
            Assert.Equal(
                "Licensing regime tightened for accelerator exports",
                result.Recalibration.EventTitle);

            // An industry event records no measured movement, so it is material only in classification: the score
            // does not move and nobody is told, which is the honest reading of "no movement was measured".
            Assert.Equal(0m, result.Recalibration.Magnitude);
            Assert.Equal(0m, result.Recalibration.OpportunityAdjustment);
            Assert.Equal(0m, result.Recalibration.RiskAdjustment);
            Assert.Null(result.Notification);

            Assert.Single(await GetRecalibrationsAsync(opportunityId));
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private async Task<EventRecalibrationResult> RecalibrateAsync(Guid eventId, bool isIndustryEvent = false)
    {
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IEventImpactService>();

        return await service.RecalibrateAsync(eventId, isIndustryEvent, CancellationToken.None);
    }

    private async Task<EventRecalibrationResult> RecalibrateIndustryEventAsync(int eventId)
    {
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IEventImpactService>();

        return await service.RecalibrateIndustryEventAsync(eventId, CancellationToken.None);
    }

    private async Task<IReadOnlyList<EventRecalibrationModel>> GetRecalibrationsAsync(Guid opportunityId)
    {
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IEventImpactService>();

        return await service.GetRecalibrationsAsync(opportunityId, 20, CancellationToken.None);
    }

    private async Task<IReadOnlyList<UserNotificationModel>> GetNotificationsAsync(bool unreadOnly)
    {
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IEventImpactService>();

        return await service.GetNotificationsAsync(unreadOnly, 100, CancellationToken.None);
    }

    private async Task<UserNotificationModel?> MarkNotificationReadAsync(Guid notificationId)
    {
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IEventImpactService>();

        return await service.MarkNotificationReadAsync(notificationId, CancellationToken.None);
    }

    /// <summary>
    /// Submits the thesis the event's words are matched against and returns the identifier of the assumption that
    /// shares significant tokens with the seeded events.
    /// </summary>
    private async Task<Guid> SubmitThesisAsync(Guid opportunityId)
    {
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IThesisService>();

        var submitted = await service.SubmitAsync(
            new ThesisDraft(
                opportunityId,
                "Accelerated computing demand outruns the market's estimate for two more years.",
                70m,
                60m,
                [
                    new AssumptionDraft(
                        null,
                        ImpactedAssumptionStatement,
                        AssumptionValidationStatus.Validated,
                        80m,
                        EventDate),
                    new AssumptionDraft(
                        null,
                        UntouchedAssumptionStatement,
                        AssumptionValidationStatus.Unverified,
                        50m,
                        null),
                ],
                [
                    new RiskFactorDraft(
                        "Export controls tighten",
                        "Further licensing restrictions would cap data-centre shipments.",
                        RiskSeverity.High,
                        35m,
                        "Track policy announcements weekly."),
                ],
                [
                    new CatalystDraft(
                        "Next-generation platform launch",
                        "A new architecture cycle lifts average selling price.",
                        EventDate.AddMonths(3),
                        CatalystImpact.Positive),
                ]),
            new ThesisActor(Guid.Parse("11111111-1111-1111-1111-111111111111"), "analyst"),
            CancellationToken.None);

        ArgumentNullException.ThrowIfNull(submitted);

        var impacted = submitted.Assumptions.Single(
            assumption => string.Equals(assumption.Statement, ImpactedAssumptionStatement, StringComparison.Ordinal));

        return impacted.AssumptionId;
    }

    private async Task<Guid> RecordCorporateEventAsync(
        Guid opportunityId,
        string classification,
        decimal riskImpact,
        decimal confidenceImpact,
        decimal expectationImpact,
        string title,
        string summary)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var recorded = new CorporateEvent
        {
            EventDate = EventDate,
            EventType = "Regulatory",
            Title = title,
            Summary = summary,
            ImpactClassification = classification,
            RiskImpact = riskImpact,
            ConfidenceImpact = confidenceImpact,
            ExpectationImpact = expectationImpact,
        };

        db.CorporateEvents.Add(recorded);
        db.Entry(recorded).Property("OpportunityId").CurrentValue = opportunityId;

        await db.SaveChangesAsync(CancellationToken.None);

        return db.Entry(recorded).Property<Guid>("Id").CurrentValue;
    }

    private async Task<int> RecordIndustryEventAsync(
        Guid opportunityId,
        string classification,
        string title,
        string summary)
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
            Title = title,
            Summary = summary,
            ImpactClassification = classification,
        };

        opportunity.IndustryProfile.IndustryEvents.Add(recorded);

        await db.SaveChangesAsync(CancellationToken.None);

        return db.Entry(recorded).Property<int>("Id").CurrentValue;
    }

    private async Task<int> CountAuditRowsAsync(Guid opportunityId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var recalibrations = await db.EventRecalibrations
            .CountAsync(row => row.OpportunityId == opportunityId, CancellationToken.None);
        var notifications = await db.UserNotifications
            .CountAsync(row => row.OpportunityId == opportunityId, CancellationToken.None);
        var assessments = await db.OpportunityMetricAssessments
            .CountAsync(row => row.OpportunityId == opportunityId, CancellationToken.None);

        return recalibrations + notifications + assessments;
    }

    /// <summary>The instant the seeded events are dated (UTC).</summary>
    private static DateTime EventDate { get; } = new(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Consecutive closes climbing from 100, one point per session.</summary>
    private static decimal[] RisingCloses(int count) =>
        Enumerable.Range(0, count).Select(index => 100m + index).ToArray();
}
