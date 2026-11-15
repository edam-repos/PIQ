namespace PIQ.Domain.Models;

/// <summary>
/// One recorded calculation of the composite intelligence scores (WI-0025). The row keeps every score with the
/// fingerprint of the evidence it was computed from, so a composite can always be reproduced and a later
/// recalculation can be shown to have moved because the evidence moved (DEC-026, DEC-039).
/// </summary>
/// <remarks>
/// The detail column carries the seven MOIF sub-scores and their explanations as JSON. The sub-scores are a derived
/// view — seven more columns would imply they are facts of their own — but the explanation of a score is evidence, and
/// evidence has to survive the calculation that produced it.
/// </remarks>
public class OpportunityMetricAssessment
{
    /// <summary>Authoritative identifier for the assessment.</summary>
    public Guid AssessmentId { get; set; }

    /// <summary>Opportunity the scores describe.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary><c>false</c> when no dimension could be scored, so no composite was derived.</summary>
    public bool IsAssessable { get; set; }

    /// <summary>Aggregated opportunity quality in effect after the calculation (0-100).</summary>
    public decimal OpportunityScore { get; set; }

    /// <summary>Measured downside in effect after the calculation (0-100, higher is riskier).</summary>
    public decimal RiskScore { get; set; }

    /// <summary>Evidence depth in effect after the calculation (0-100).</summary>
    public decimal ConfidenceScore { get; set; }

    /// <summary>Environment stability in effect after the calculation (0-100).</summary>
    public decimal PredictabilityScore { get; set; }

    /// <summary>Sensitivity to event impact in effect after the calculation (0-100).</summary>
    public decimal EventSensitivityScore { get; set; }

    /// <summary>Thesis health in effect after the calculation, when the thesis was assessable.</summary>
    public decimal? ThesisHealthScore { get; set; }

    /// <summary>How many of the seven MOIF dimensions the recorded evidence could score.</summary>
    public int AvailableDimensionCount { get; set; }

    /// <summary>Digest of the evidence the composite was computed from.</summary>
    public string EvidenceFingerprint { get; set; } = string.Empty;

    /// <summary>Human-readable explanation of the composite, produced by the same calculation.</summary>
    public string Rationale { get; set; } = string.Empty;

    /// <summary>The seven sub-scores with their explanations, as a JSON array.</summary>
    public string DimensionDetailJson { get; set; } = "[]";

    /// <summary>Risk points added by an event recalibration; zero for an ordinary assessment (WI-0029).</summary>
    public decimal RiskAdjustment { get; set; }

    /// <summary>Confidence points added (normally subtracted) by an event recalibration (WI-0029).</summary>
    public decimal ConfidenceAdjustment { get; set; }

    /// <summary>Opportunity points added (normally subtracted) by an event recalibration (WI-0029).</summary>
    public decimal OpportunityAdjustment { get; set; }

    /// <summary>The event that triggered a recalibration, when one did (WI-0029).</summary>
    public Guid? TriggerEventId { get; set; }

    /// <summary>Instant the calculation was recorded (UTC).</summary>
    public DateTime CalculatedAt { get; set; }
}
