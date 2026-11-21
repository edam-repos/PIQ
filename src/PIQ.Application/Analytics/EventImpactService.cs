using System.Globalization;
using System.Text.Json;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Analytics;

/// <summary>
/// Default <see cref="IEventImpactService"/> (WI-0029). It wires the four steps of the recalibration pipeline together
/// and does no arithmetic of its own: <see cref="EventImpactCalculator"/> decides the impact,
/// <see cref="EventScoreAdjustmentCalculator"/> turns that decision into the composite-score movement, and
/// <see cref="IOpportunityMetricsService"/> recomputes and persists the scores (<c>AGENTS.md</c> §2).
/// </summary>
/// <remarks>
/// <para>
/// <b>Step 1 — resolution.</b> The event's owning opportunity is read from the recorded shadow foreign key. An event
/// that resolves to no opportunity returns a <see cref="EventRecalibrationOutcome.NotFound"/> outcome and writes
/// nothing: a recalibration attached to a guessed opportunity would be an audit row about the wrong company.
/// </para>
/// <para>
/// <b>Step 2 — impact.</b> The recorded event is reduced to an <see cref="EventImpactSignal"/> and assessed against
/// the opportunity's thesis assumptions, which is what implicates the assumptions whose statements share significant
/// tokens with the event's text.
/// </para>
/// <para>
/// <b>Step 3 — significance.</b> Two decisions are taken, and they are deliberately different ones. Whether the scores
/// <em>move</em> is decided by materiality: an event is material when the assessment measured a non-zero magnitude on
/// the negative or positive half of the scale, and a material event always recalibrates by the arithmetic in
/// <see cref="EventScoreAdjustmentCalculator"/>; an immaterial one (no measured movement, or a neutral classification)
/// still records the recalibration, with all three adjustments zero, so the trail says "assessed, nothing to move"
/// rather than leaving a gap. Whether a person is <em>told</em> is decided by
/// <see cref="EventImpactAssessment.RequiresNotification"/>, the calculator's stricter rule (a negative event at or
/// above <see cref="EventImpactCalculator.NotificationThreshold"/>), so a material event may recalibrate silently
/// while a notifiable one may never be silent.
/// </para>
/// <para>
/// <b>Step 4 — recalibration.</b> The composite scores are recomputed and persisted with the event named as their
/// trigger, and the recalibration row records the assessment that resulted. When the event required a notification,
/// the notification is staged with it and both are committed in one <c>SaveChangesAsync</c>: a notification can never
/// name a recalibration that was not written, and a recalibration can never need a notification that was lost.
/// </para>
/// </remarks>
public sealed class EventImpactService : IEventImpactService
{
    /// <summary>Maximum length of a notification's headline, matching the column the row is written to.</summary>
    private const int NotificationTitleLength = 256;

    /// <summary>Maximum length of an event type copied onto the recalibration, matching its column.</summary>
    private const int EventTypeLength = 128;

    /// <summary>Maximum length of an event title copied onto the recalibration, matching its column.</summary>
    private const int EventTitleLength = 256;

    private static readonly JsonSerializerOptions IdSerialization = new(JsonSerializerDefaults.Web);

    private readonly IEventRecalibrationRepository _recalibrations;
    private readonly IOpportunityMetricsService _metrics;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="recalibrations">Event, assumption, recalibration and notification reads and writes.</param>
    /// <param name="metrics">Composite score recalculation over the system of record.</param>
    /// <param name="timeProvider">Clock for the recorded instants.</param>
    public EventImpactService(
        IEventRecalibrationRepository recalibrations,
        IOpportunityMetricsService metrics,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(recalibrations);
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _recalibrations = recalibrations;
        _metrics = metrics;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Corporate events are keyed by a <see cref="Guid"/> and are reachable through this method. Industry events are
    /// recorded in an owned collection of the opportunity's industry profile and keyed by an integer identity, so a
    /// <see cref="Guid"/> cannot address one; asking for one here is answered with
    /// <see cref="EventRecalibrationOutcome.NotFound"/> rather than attaching the recalibration to a guessed row. Use
    /// <see cref="RecalibrateIndustryEventAsync"/> with that integer to run the same pipeline for an industry event.
    /// </remarks>
    public async Task<EventRecalibrationResult> RecalibrateAsync(
        Guid eventId,
        bool isIndustryEvent,
        CancellationToken cancellationToken = default)
    {
        if (isIndustryEvent)
        {
            // See the remarks: the industry table's key is an integer, so there is no Guid-addressed industry event to
            // find. Nothing is written, which is the honest answer to a question the platform cannot answer.
            return new EventRecalibrationResult(EventRecalibrationOutcome.NotFound, null, null);
        }

        // Step 1: the event must resolve to the opportunity whose score it moves, or nothing happens at all.
        var source = await _recalibrations
            .FindCorporateEventAsync(eventId, cancellationToken)
            .ConfigureAwait(false);

        if (source is null)
        {
            return new EventRecalibrationResult(EventRecalibrationOutcome.NotFound, null, null);
        }

        // Step 2a: an event that records no movement may still have caused one. The recorded impacts are evidence and
        // always win; only an event that recorded none is measured, from the sessions the record already holds.
        var reaction = await MeasureReactionAsync(
                source.OpportunityId,
                source.Event.EventDate,
                EventImpactSignal.FromCorporateEvent(source.Event),
                cancellationToken)
            .ConfigureAwait(false);

        return await RunAsync(
                source.OpportunityId,
                reaction.Signal,
                eventId,
                reaction.Measurement,
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<EventRecalibrationResult> RecalibrateIndustryEventAsync(
        int eventId,
        CancellationToken cancellationToken = default)
    {
        var source = await _recalibrations
            .FindIndustryEventAsync(eventId, cancellationToken)
            .ConfigureAwait(false);

        if (source is null)
        {
            return new EventRecalibrationResult(EventRecalibrationOutcome.NotFound, null, null);
        }

        // An industry event has no Guid key, so the recalibration records its source by category and title instead of
        // a trigger identifier (see <see cref="EventRecalibrationModel.TriggerEventId"/>). Its impact is not measured
        // from a price reaction: a macro observation's effect is on the sector, and one ticker's move after it is at
        // least as likely to be that company's news as the rate decision.
        return await RunAsync(
                source.OpportunityId,
                EventImpactSignal.FromIndustryEvent(source.Event),
                triggerEventId: null,
                measurement: null,
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Adds a measured movement to an event that recorded none (WI-0085). A recorded impact is evidence and is never
    /// replaced by a derived one; an event that recorded nothing is measured against the sessions already in the
    /// system of record, so a filing the platform ingested can still move the scores that describe it. When the
    /// reaction cannot be measured — no baseline, or no session after the event yet — the event keeps its recorded
    /// silence and the recalibration says why.
    /// </summary>
    /// <param name="opportunityId">Opportunity whose sessions are measured.</param>
    /// <param name="eventDate">Date the event occurred.</param>
    /// <param name="recorded">The signal the recorded event produces on its own.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The signal to assess, with the measurement that produced it when one was taken.</returns>
    private async Task<ReactionAwareSignal> MeasureReactionAsync(
        Guid opportunityId,
        DateTime eventDate,
        EventImpactSignal recorded,
        CancellationToken cancellationToken)
    {
        if (recorded.ConfidenceImpact != 0m
            || recorded.RiskImpact != 0m
            || recorded.ExpectationImpact != 0m)
        {
            return new ReactionAwareSignal(recorded, null);
        }

        var bars = await _recalibrations
            .GetReactionBarsAsync(opportunityId, eventDate, cancellationToken)
            .ConfigureAwait(false);

        var measurement = EventReactionMeasurer.Measure(eventDate, bars);

        if (!measurement.IsMeasured)
        {
            // The measurement's own rationale is carried to the recalibration, so "assessed, nothing moved" also says
            // whether that was because nothing was recorded or because nothing could be measured.
            return new ReactionAwareSignal(recorded, measurement);
        }

        return new ReactionAwareSignal(
            recorded with
            {
                ConfidenceImpact = measurement.ConfidenceImpact,
                RiskImpact = measurement.RiskImpact,
                ExpectationImpact = measurement.ExpectationImpact,
            },
            measurement);
    }

    /// <summary>
    /// The pipeline both event kinds share: assess the resolved event against the opportunity's thesis, decide what
    /// moves, recompute the composite scores, and record the recalibration and the notification it raised.
    /// </summary>
    private async Task<EventRecalibrationResult> RunAsync(
        Guid opportunityId,
        EventImpactSignal signal,
        Guid? triggerEventId,
        EventReactionMeasurement? measurement,
        CancellationToken cancellationToken)
    {
        // Step 2: assess the recorded event against the thesis the opportunity carries.
        var assumptions = await _recalibrations
            .GetAssumptionsAsync(opportunityId, cancellationToken)
            .ConfigureAwait(false);

        var assessment = EventImpactCalculator.Assess(signal, assumptions);

        // Step 3: decide what moves. The calculator's own risk and confidence intents are carried across unchanged;
        // only an immaterial event zeroes them, which is how "material always recalibrates" stays honest.
        var adjustment = EventScoreAdjustmentCalculator.Compute(
            assessment.Classification,
            assessment.Magnitude,
            assessment.RiskAdjustment,
            assessment.ConfidenceAdjustment);

        // Step 4: recompute and persist the composite scores, naming the event as their trigger.
        var composite = await _metrics
            .AssessAsync(
                opportunityId,
                new OpportunityScoreAdjustment(
                    adjustment.OpportunityPoints,
                    adjustment.RiskPoints,
                    adjustment.ConfidencePoints,
                    triggerEventId),
                cancellationToken)
            .ConfigureAwait(false);

        var assessmentId = composite.Assessment?.AssessmentId;
        var occurredAt = _timeProvider.GetUtcNow().UtcDateTime;
        var recalibrationId = Guid.NewGuid();
        var requiresNotification = assessment.RequiresNotification;

        var recalibration = new EventRecalibration
        {
            RecalibrationId = recalibrationId,
            OpportunityId = opportunityId,
            TriggerEventId = triggerEventId,
            EventType = Truncate(signal.EventType, EventTypeLength),
            EventTitle = Truncate(signal.Title, EventTitleLength),
            Classification = assessment.Classification,
            Magnitude = assessment.Magnitude,
            RequiresNotification = requiresNotification,
            OpportunityAdjustment = adjustment.OpportunityPoints,
            RiskAdjustment = adjustment.RiskPoints,
            ConfidenceAdjustment = adjustment.ConfidencePoints,
            ImpactedAssumptionCount = assessment.ImpactedAssumptionIds.Count,
            ImpactedAssumptionIdsJson = SerializeIds(assessment.ImpactedAssumptionIds),
            AssessmentId = assessmentId,
            Rationale = BuildRationale(assessment, adjustment, assessmentId, occurredAt, measurement),
            OccurredAt = occurredAt,
        };

        await _recalibrations.AddRecalibrationAsync(recalibration, cancellationToken).ConfigureAwait(false);

        UserNotification? notification = null;

        if (requiresNotification)
        {
            notification = new UserNotification
            {
                NotificationId = Guid.NewGuid(),
                OpportunityId = opportunityId,
                RecalibrationId = recalibrationId,
                Title = Truncate(BuildNotificationTitle(signal), NotificationTitleLength),
                Message = BuildNotificationMessage(signal, assessment, adjustment),
                Severity = NotificationSeverity.FromClassification(assessment.Classification),
                IsRead = false,
                CreatedAt = occurredAt,
            };

            await _recalibrations.AddNotificationAsync(notification, cancellationToken).ConfigureAwait(false);
        }

        // One unit of work for the whole audit trail: the recalibration and the notification it raised commit
        // together, so neither can exist without the other (DEC-033).
        await _recalibrations.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new EventRecalibrationResult(
            EventRecalibrationOutcome.Recalibrated,
            ToModel(recalibration),
            notification is null ? null : ToModel(notification));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EventRecalibrationModel>> GetRecalibrationsAsync(
        Guid opportunityId,
        int take = 20,
        CancellationToken cancellationToken = default)
    {
        var recalibrations = await _recalibrations
            .GetRecalibrationsAsync(opportunityId, take, cancellationToken)
            .ConfigureAwait(false);

        return recalibrations.Select(ToModel).ToArray();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<UserNotificationModel>> GetNotificationsAsync(
        bool unreadOnly = false,
        int take = 20,
        CancellationToken cancellationToken = default)
    {
        var notifications = await _recalibrations
            .GetNotificationsAsync(unreadOnly, take, cancellationToken)
            .ConfigureAwait(false);

        return notifications.Select(ToModel).ToArray();
    }

    /// <inheritdoc />
    public async Task<UserNotificationModel?> MarkNotificationReadAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        var notification = await _recalibrations
            .FindNotificationForUpdateAsync(notificationId, cancellationToken)
            .ConfigureAwait(false);

        if (notification is null)
        {
            return null;
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = _timeProvider.GetUtcNow().UtcDateTime;

            await _recalibrations.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return ToModel(notification);
    }

    /// <summary>
    /// The explanation that travels with the recalibration, built from the numbers the row reports so the two cannot
    /// disagree. It names the assessment's own reasoning, the three point movements, whether they were applied and
    /// which assessment carries the recomputed scores; when the movement was measured rather than recorded, it says
    /// so and reports the closes and the arithmetic behind it.
    /// </summary>
    private static string BuildRationale(
        EventImpactAssessment assessment,
        EventScoreAdjustment adjustment,
        Guid? assessmentId,
        DateTime occurredAt,
        EventReactionMeasurement? measurement)
    {
        var material = EventScoreAdjustmentCalculator.IsMaterial(assessment.Classification, assessment.Magnitude)
            ? "material"
            : "immaterial";

        var measured = measurement is null
            ? string.Empty
            : string.Create(CultureInfo.InvariantCulture, $" {measurement.Rationale}");

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{assessment.Rationale} The assessment is {material}: opportunity {adjustment.OpportunityPoints:0.##}, risk {adjustment.RiskPoints:0.##} and confidence {adjustment.ConfidencePoints:0.##} points were applied at {occurredAt:O}; composite assessment {(assessmentId?.ToString("D") ?? "none")}.{measured}");
    }

    /// <summary>
    /// The headline of the notification: the event's category and its own words, so the list is readable without
    /// opening the recalibration behind it.
    /// </summary>
    private static string BuildNotificationTitle(EventImpactSignal signal) =>
        string.IsNullOrWhiteSpace(signal.EventType)
            ? signal.Title
            : string.Create(CultureInfo.InvariantCulture, $"{signal.EventType}: {signal.Title}");

    /// <summary>
    /// What the notification says: which event, how it was classified, how far the scores moved, how many assumptions
    /// it touches and what the calculation concluded. Every number in it is one the recalibration also records.
    /// </summary>
    private static string BuildNotificationMessage(
        EventImpactSignal signal,
        EventImpactAssessment assessment,
        EventScoreAdjustment adjustment) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"A {(string.IsNullOrEmpty(signal.EventType) ? "recorded" : signal.EventType)} event (\"{signal.Title}\") was classified {assessment.Classification} at magnitude {assessment.Magnitude:0.##}. " +
            $"The opportunity score moved {adjustment.OpportunityPoints:0.##} points, risk {adjustment.RiskPoints:0.##} and confidence {adjustment.ConfidencePoints:0.##}; " +
            $"{assessment.ImpactedAssumptionIds.Count} thesis assumption(s) share significant tokens with the event. {assessment.Rationale}");

    private static string SerializeIds(IReadOnlyList<Guid> assumptionIds) =>
        JsonSerializer.Serialize(assumptionIds, IdSerialization);

    private static IReadOnlyList<Guid> DeserializeIds(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<Guid[]>(json, IdSerialization) ?? [];
        }
        catch (JsonException)
        {
            // A row written by an older shape must not make the audit unreadable: the count and the rationale are the
            // record, the identifier list is the elaboration.
            return [];
        }
    }

    /// <summary>Cuts a text to the length of the column it is written to, leaving already-short text untouched.</summary>
    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }

    private static EventRecalibrationModel ToModel(EventRecalibration recalibration)
    {
        ArgumentNullException.ThrowIfNull(recalibration);

        return new EventRecalibrationModel(
            recalibration.RecalibrationId,
            recalibration.OpportunityId,
            recalibration.TriggerEventId,
            recalibration.EventType,
            recalibration.EventTitle,
            recalibration.Classification,
            recalibration.Magnitude,
            recalibration.RequiresNotification,
            recalibration.OpportunityAdjustment,
            recalibration.RiskAdjustment,
            recalibration.ConfidenceAdjustment,
            DeserializeIds(recalibration.ImpactedAssumptionIdsJson),
            recalibration.AssessmentId,
            recalibration.Rationale,
            recalibration.OccurredAt);
    }

    private static UserNotificationModel ToModel(UserNotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);

        return new UserNotificationModel(
            notification.NotificationId,
            notification.OpportunityId,
            notification.RecalibrationId,
            notification.Title,
            notification.Message,
            notification.Severity,
            notification.IsRead,
            notification.CreatedAt,
            notification.ReadAt);
    }

    /// <summary>
    /// The signal the pipeline assesses, paired with the measurement that produced it. The measurement is
    /// <c>null</c> when the event recorded its own movement, and a not-measured measurement when one was attempted and
    /// could not be taken — the recalibration records which of the three happened.
    /// </summary>
    private sealed record ReactionAwareSignal(EventImpactSignal Signal, EventReactionMeasurement? Measurement);
}
