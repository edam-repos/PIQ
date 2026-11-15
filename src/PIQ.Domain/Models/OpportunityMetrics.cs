namespace PIQ.Domain.Models;

/// <summary>
/// PIQ composite intelligence scores (PIQ 05, Domain 17). Quantitatively derived facts that the AI
/// layer may explain but must never override.
/// </summary>
public class OpportunityMetrics
{
    /// <summary>Composite opportunity quality score (0-100).</summary>
    public decimal OpportunityScore { get; set; }

    /// <summary>Composite multi-domain risk score (0-100).</summary>
    public decimal RiskScore { get; set; }

    /// <summary>Depth of supporting evidence for the opportunity (0-100).</summary>
    public decimal ConfidenceScore { get; set; }

    /// <summary>Stability of the operating environment (0-100).</summary>
    public decimal PredictabilityScore { get; set; }

    /// <summary>Health of the underlying investment thesis (0-100).</summary>
    public decimal ThesisHealthScore { get; set; }

    /// <summary>Completeness of the knowledge base supporting the opportunity (0-100).</summary>
    public decimal KnowledgeCompletenessScore { get; set; }

    /// <summary>Sensitivity of the opportunity to event impact (0-100).</summary>
    public decimal EventSensitivityScore { get; set; }

    /// <summary>Impact of the opportunity on total portfolio composition (0-100).</summary>
    public decimal PortfolioImpactScore { get; set; }
}
