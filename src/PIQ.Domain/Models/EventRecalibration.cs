namespace PIQ.Domain.Models;

/// <summary>
/// One recorded event recalibration (WI-0029): which event triggered it, what the impact calculation concluded, how
/// many opportunity points it moved, which assessment it produced, and whether it asked for human attention.
/// </summary>
/// <remarks>
/// The recalibration is the audit trail of a score that moved without a person moving it. Keeping the four pipeline
/// steps' outputs here — the impacted assumptions, the significance decision, the adjustments and the assessment it
/// produced — means a later reader can answer "why did this score fall on that date" from the record alone.
/// </remarks>
public class EventRecalibration
{
    /// <summary>Authoritative identifier for the recalibration.</summary>
    public Guid RecalibrationId { get; set; }

    /// <summary>Opportunity whose scores were recalibrated.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary>Source event that triggered the recalibration.</summary>
    public Guid? TriggerEventId { get; set; }

    /// <summary>Recorded event type, copied so the audit survives the event row being removed.</summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>Recorded event title, copied for the same reason.</summary>
    public string EventTitle { get; set; } = string.Empty;

    /// <summary>Impact classification the calculation concluded.</summary>
    public string Classification { get; set; } = string.Empty;

    /// <summary>Impact magnitude in 0–100.</summary>
    public decimal Magnitude { get; set; }

    /// <summary>Whether the classification and magnitude require a visible notification.</summary>
    public bool RequiresNotification { get; set; }

    /// <summary>Opportunity points the recalibration applied.</summary>
    public decimal OpportunityAdjustment { get; set; }

    /// <summary>Risk points the recalibration applied.</summary>
    public decimal RiskAdjustment { get; set; }

    /// <summary>Confidence points the recalibration applied.</summary>
    public decimal ConfidenceAdjustment { get; set; }

    /// <summary>How many assumptions the event's text implicated.</summary>
    public int ImpactedAssumptionCount { get; set; }

    /// <summary>The implicated assumption identifiers as a JSON array.</summary>
    public string ImpactedAssumptionIdsJson { get; set; } = "[]";

    /// <summary>The composite assessment the recalibration recorded, when it recorded one.</summary>
    public Guid? AssessmentId { get; set; }

    /// <summary>Human-readable explanation of the recalibration.</summary>
    public string Rationale { get; set; } = string.Empty;

    /// <summary>Instant the recalibration was recorded (UTC).</summary>
    public DateTime OccurredAt { get; set; }
}
