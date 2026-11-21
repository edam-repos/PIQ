namespace PIQ.Domain.Models;

/// <summary>
/// One recorded expectation-governance and scenario analysis (WI-0026). The row keeps the three scenarios the recorded
/// expectations imply, how well the record has been kept (resolved share and realised variance), and the fingerprint
/// of the evidence the analysis read.
/// </summary>
/// <remarks>
/// A scenario here is the range the recorded expectations support, not a forecast: <c>Base</c> is the central value
/// the record implies and <c>Bear</c>/<c>Bull</c> are that value displaced by the dispersion of the recorded
/// expectations. When the record cannot support a range the row says so — <c>null</c> scenario values, never zeroes
/// (DEC-042).
/// </remarks>
public class ExpectationScenarioAssessment
{
    /// <summary>Authoritative identifier for the assessment.</summary>
    public Guid AssessmentId { get; set; }

    /// <summary>Opportunity the assessment describes.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary>
    /// The measure the analysis read: the expectation category the scenarios describe. Without it a stored assessment
    /// cannot say what it is about without parsing its own rationale (WI-0083).
    /// </summary>
    public string ExpectationType { get; set; } = string.Empty;

    /// <summary><c>false</c> when the recorded expectations could not support a scenario range.</summary>
    public bool IsAssessable { get; set; }

    /// <summary>Central value the recorded expectations imply, in the recorded unit.</summary>
    public decimal Anchor { get; set; }

    /// <summary>Dispersion (one standard deviation) of the recorded expectations.</summary>
    public decimal Dispersion { get; set; }

    /// <summary>Lower scenario, when one is supported.</summary>
    public decimal? Bear { get; set; }

    /// <summary>Central scenario, when one is supported.</summary>
    public decimal? Base { get; set; }

    /// <summary>Upper scenario, when one is supported.</summary>
    public decimal? Bull { get; set; }

    /// <summary>Mean recorded variance of the expectations that have resolved, in percent.</summary>
    public decimal? RealisedVariancePercent { get; set; }

    /// <summary>How many expectations were recorded for the measure.</summary>
    public int ExpectationCount { get; set; }

    /// <summary>How many of them have a recorded outcome.</summary>
    public int ResolvedCount { get; set; }

    /// <summary>Digest of the evidence the analysis read.</summary>
    public string EvidenceFingerprint { get; set; } = string.Empty;

    /// <summary>Human-readable explanation of the analysis.</summary>
    public string Rationale { get; set; } = string.Empty;

    /// <summary>Instant the analysis was recorded (UTC).</summary>
    public DateTime CalculatedAt { get; set; }
}
