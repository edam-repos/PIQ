using System.Text.Json;

namespace PIQ.Client.Shared;

/// <summary>
/// One recorded event-metadata row as <c>GET /api/events/metadata</c> returns it. <see cref="PayloadParsed"/> is the
/// important field for a view: when the stored text was not valid JSON the platform says so and keeps the raw text,
/// and a timeline must say that instead of pretending it understood the row (<c>DEC-044</c>).
/// </summary>
/// <param name="Id">Event identity, derived from the ingestion fingerprint.</param>
/// <param name="OpportunityId">Canonical opportunity the event belongs to, absent when the row names none.</param>
/// <param name="EventType">Recorded event class, for example <c>CorporateEvent</c>.</param>
/// <param name="EventTimestamp">Instant the event occurred (UTC).</param>
/// <param name="Source">Provider or subsystem that raised the event.</param>
/// <param name="Payload">The stored payload as JSON, exactly as the platform kept it.</param>
/// <param name="PayloadParsed">Whether the stored text was a valid JSON document.</param>
/// <param name="CreatedAt">Instant the row was written (UTC), when the store recorded one.</param>
public sealed record RecordedEventMetadata(
    Guid Id,
    Guid? OpportunityId,
    string EventType,
    DateTime EventTimestamp,
    string Source,
    JsonElement Payload,
    bool PayloadParsed,
    DateTime? CreatedAt);

/// <summary>
/// One recorded event recalibration: what the impact calculation concluded and which composite points it moved. The
/// adjustments are recorded values, so a timeline shows them as recorded rather than recomputing a change.
/// </summary>
/// <param name="RecalibrationId">Identifier of the recorded recalibration.</param>
/// <param name="OpportunityId">Opportunity whose scores were recalibrated.</param>
/// <param name="TriggerEventId">The event that forced the recalibration, when one was named.</param>
/// <param name="EventType">Event category copied onto the recalibration.</param>
/// <param name="EventTitle">Event headline copied onto the recalibration.</param>
/// <param name="Classification">Impact classification the calculation concluded.</param>
/// <param name="Magnitude">Recorded impact magnitude, 0–100.</param>
/// <param name="RequiresNotification">Whether the event demanded a visible notification.</param>
/// <param name="OpportunityAdjustment">Opportunity points applied.</param>
/// <param name="RiskAdjustment">Risk points applied (positive means riskier).</param>
/// <param name="ConfidenceAdjustment">Confidence points applied.</param>
/// <param name="ImpactedAssumptionIds">Thesis assumptions the event implicated.</param>
/// <param name="AssessmentId">The composite assessment the recalibration recorded, when it recorded one.</param>
/// <param name="Rationale">Explanation of the classification and the movement.</param>
/// <param name="OccurredAt">Instant the recalibration was recorded (UTC).</param>
public sealed record RecordedRecalibration(
    Guid RecalibrationId,
    Guid OpportunityId,
    Guid? TriggerEventId,
    string EventType,
    string EventTitle,
    string Classification,
    decimal Magnitude,
    bool RequiresNotification,
    decimal OpportunityAdjustment,
    decimal RiskAdjustment,
    decimal ConfidenceAdjustment,
    IReadOnlyList<Guid> ImpactedAssumptionIds,
    Guid? AssessmentId,
    string Rationale,
    DateTime OccurredAt);

/// <summary>
/// One recorded notification. <see cref="IsRead"/> and <see cref="ReadAt"/> are the record of whether a person has
/// acknowledged it; the dashboard shows that state rather than guessing it.
/// </summary>
/// <param name="NotificationId">Identifier of the recorded notification.</param>
/// <param name="OpportunityId">Opportunity the notification concerns.</param>
/// <param name="RecalibrationId">Recalibration that produced it, when one did.</param>
/// <param name="Title">Short headline.</param>
/// <param name="Message">Full text explaining what changed and why.</param>
/// <param name="Severity">Recorded severity: Critical or Attention.</param>
/// <param name="IsRead">Whether a person has acknowledged it.</param>
/// <param name="CreatedAt">Instant it was raised (UTC).</param>
/// <param name="ReadAt">Instant a person acknowledged it (UTC), absent when nobody did.</param>
public sealed record RecordedNotification(
    Guid NotificationId,
    Guid OpportunityId,
    Guid? RecalibrationId,
    string Title,
    string Message,
    string Severity,
    bool IsRead,
    DateTime CreatedAt,
    DateTime? ReadAt);
