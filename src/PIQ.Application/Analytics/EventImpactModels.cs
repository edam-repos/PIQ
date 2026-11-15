using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.Application.Analytics;

/// <summary>
/// The platform's two words for how loudly a notification asks for attention (WI-0029). They are vocabulary, not free
/// text: <see cref="UserNotification.Severity"/> stores one of them, so a typo is impossible and a reader can group
/// notifications without parsing a sentence.
/// </summary>
public static class NotificationSeverity
{
    /// <summary>
    /// The event materially undermines the thesis: a strong negative classification, which is the only kind of event
    /// that reaches the notification threshold. A person should look at this before the next session opens.
    /// </summary>
    public const string Critical = "Critical";

    /// <summary>Everything else that must be surfaced: a negative event that is material but not a strong negative.</summary>
    public const string Attention = "Attention";

    /// <summary>Every value the platform accepts.</summary>
    public static IReadOnlyList<string> All { get; } = [Critical, Attention];

    /// <summary>Answers whether a recorded value is one of the two levels.</summary>
    /// <param name="value">Candidate value, as recorded.</param>
    /// <returns><c>true</c> when the value is one of <see cref="All"/>.</returns>
    public static bool IsKnown(string? value) =>
        value is not null && All.Contains(value, StringComparer.Ordinal);

    /// <summary>
    /// Derives the severity of one notification from what the assessment concluded. A strong negative is critical
    /// because it is the strongest thing the scale can say about a recorded event; every other notifiable event —
    /// which, by the calculator's own rule, is a negative one — is attention. The decision is deliberately a function
    /// of the classification alone so it cannot drift from the record it describes.
    /// </summary>
    /// <param name="classification">Classification the assessment reported.</param>
    /// <returns><see cref="Critical"/> or <see cref="Attention"/>.</returns>
    public static string FromClassification(string? classification) =>
        string.Equals(classification, EventImpactClassification.StrongNegative, StringComparison.Ordinal)
            ? Critical
            : Attention;
}

/// <summary>
/// One recorded recalibration as the API reports it (WI-0029): the event that caused it, what the impact calculation
/// concluded, the points the opportunity's composites moved, and the assessment the recalibration produced.
/// </summary>
/// <param name="RecalibrationId">Identifier of the recorded recalibration.</param>
/// <param name="OpportunityId">Opportunity whose scores were recalibrated.</param>
/// <param name="TriggerEventId">The event that forced the recalibration, when one was named.</param>
/// <param name="EventType">Event category, copied onto the recalibration.</param>
/// <param name="EventTitle">Event headline, copied onto the recalibration.</param>
/// <param name="Classification">Impact classification the calculation concluded.</param>
/// <param name="Magnitude">Impact magnitude, 0–100.</param>
/// <param name="RequiresNotification">Whether the event demanded a visible notification.</param>
/// <param name="OpportunityAdjustment">Opportunity points applied (negative for a negative event).</param>
/// <param name="RiskAdjustment">Risk points applied (positive means riskier).</param>
/// <param name="ConfidenceAdjustment">Confidence points applied.</param>
/// <param name="ImpactedAssumptionIds">Thesis assumptions whose text the event implicated.</param>
/// <param name="AssessmentId">The composite assessment the recalibration recorded, when it recorded one.</param>
/// <param name="Rationale">Explanation of the classification, the movement and the notification decision.</param>
/// <param name="OccurredAt">Instant the recalibration was recorded (UTC).</param>
public sealed record EventRecalibrationModel(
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

/// <summary>One notification as the notification centre reports it (WI-0029).</summary>
/// <param name="NotificationId">Identifier of the recorded notification.</param>
/// <param name="OpportunityId">Opportunity the notification concerns.</param>
/// <param name="RecalibrationId">Recalibration that produced it, when one did.</param>
/// <param name="Title">Short headline shown in a list.</param>
/// <param name="Message">Full text explaining what changed and why.</param>
/// <param name="Severity">One of <see cref="NotificationSeverity"/>.</param>
/// <param name="IsRead">Whether a person has acknowledged it.</param>
/// <param name="CreatedAt">Instant it was raised (UTC).</param>
/// <param name="ReadAt">Instant a person acknowledged it (UTC), when one did.</param>
public sealed record UserNotificationModel(
    Guid NotificationId,
    Guid OpportunityId,
    Guid? RecalibrationId,
    string Title,
    string Message,
    string Severity,
    bool IsRead,
    DateTime CreatedAt,
    DateTime? ReadAt);

/// <summary>What one recalibration request concluded.</summary>
public enum EventRecalibrationOutcome
{
    /// <summary>The event was assessed, the scores were recalibrated and the recalibration was recorded.</summary>
    Recalibrated,

    /// <summary>No recorded event exists with that identifier, so nothing was assessed or written.</summary>
    NotFound,
}

/// <summary>Result of a recalibration request.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Recalibration">The recorded recalibration when one was produced.</param>
/// <param name="Notification">The notification raised with it, or <c>null</c> when the event was not material.</param>
public sealed record EventRecalibrationResult(
    EventRecalibrationOutcome Outcome,
    EventRecalibrationModel? Recalibration,
    UserNotificationModel? Notification);
