namespace PIQ.Domain.Models;

/// <summary>
/// Living investment thesis for an opportunity (PIQ 05, Domain 11 - Investment Thesis Management).
/// PIQ records reasoning, not just positions: the thesis statement, explicit assumptions, risks
/// and catalysts, together with confidence, predictability and health scores.
/// </summary>
public class InvestmentThesis
{
    /// <summary>Authoritative identifier for the thesis.</summary>
    public Guid ThesisId { get; set; }

    /// <summary>Narrative statement of the investment rationale.</summary>
    public string ThesisStatement { get; set; } = string.Empty;

    /// <summary>Confidence: depth of supporting evidence (0-100).</summary>
    public decimal ConfidenceScore { get; set; }

    /// <summary>Predictability: stability of the operating environment (0-100).</summary>
    public decimal PredictabilityScore { get; set; }

    /// <summary>Thesis health: whether the underlying assumptions are holding (0-100).</summary>
    public decimal ThesisHealthScore { get; set; }

    /// <summary>Where the thesis sits in its lifecycle (WI-0022). Written only by the lifecycle service, which records
    /// the transition alongside it; the entity deliberately exposes no method that jumps states (DEC-027).</summary>
    public ThesisLifecycleState LifecycleState { get; set; } = ThesisLifecycleState.Created;

    /// <summary>
    /// Whether the last health assessment demands a human decision — contradiction was recorded, or the score
    /// fell below the review threshold (WI-0023). A degraded score is never silent.
    /// </summary>
    public bool RequiresHumanReview { get; set; }

    /// <summary>Instant of the last recorded health assessment (UTC), or <c>null</c> when never assessed.</summary>
    public DateTime? LastHealthAssessmentAt { get; set; }

    /// <summary>Explicit, individually evaluable assumptions behind the thesis.</summary>
    public ICollection<Assumption> Assumptions { get; set; } = new List<Assumption>();

    /// <summary>Named risk factors that could invalidate the thesis.</summary>
    public ICollection<RiskFactor> Risks { get; set; } = new List<RiskFactor>();

    /// <summary>Catalysts expected to move the thesis forward.</summary>
    public ICollection<Catalyst> Catalysts { get; set; } = new List<Catalyst>();
}

/// <summary>
/// An explicit, individually evaluable thesis assumption. PIQ 05 references this type as part of
/// <see cref="InvestmentThesis.Assumptions"/>; the validation fields support continuous assumption auditing.
/// </summary>
public class Assumption
{
    /// <summary>Identifier used to trace evidence and audit history for the assumption.</summary>
    public Guid AssumptionId { get; set; }

    /// <summary>The assumption expressed as a testable statement.</summary>
    public string Statement { get; set; } = string.Empty;

    /// <summary>Validation state (Unverified, Validated, Challenged, Contradicted).</summary>
    public string ValidationStatus { get; set; } = string.Empty;

    /// <summary>Current confidence that the assumption holds (0-100).</summary>
    public decimal ConfidenceScore { get; set; }

    /// <summary>Date the assumption was last evaluated against new evidence.</summary>
    public DateTime? LastEvaluatedDate { get; set; }
}

/// <summary>
/// A risk factor attached to a thesis. PIQ 05 references this type as part of
/// <see cref="InvestmentThesis.Risks"/> without prescribing its fields.
/// </summary>
public class RiskFactor
{
    /// <summary>Short name of the risk.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Description of the risk and how it would affect the thesis.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Severity classification (Low, Moderate, High, Severe).</summary>
    public string Severity { get; set; } = string.Empty;

    /// <summary>Estimated likelihood expressed as a percentage.</summary>
    public decimal ProbabilityPercent { get; set; }

    /// <summary>Mitigation or monitoring approach applied to the risk.</summary>
    public string Mitigation { get; set; } = string.Empty;
}

/// <summary>
/// A catalyst expected to advance the thesis. PIQ 05 references this type as part of
/// <see cref="InvestmentThesis.Catalysts"/> without prescribing its fields.
/// </summary>
public class Catalyst
{
    /// <summary>Short name of the catalyst.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Description of the expected event or development.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Expected date the catalyst materializes, when known.</summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Expected impact on the thesis (Strong Positive through Strong Negative).</summary>
    public string PotentialImpact { get; set; } = string.Empty;
}
