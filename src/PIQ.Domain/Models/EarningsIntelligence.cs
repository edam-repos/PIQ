namespace PIQ.Domain.Models;

/// <summary>
/// Earnings history, estimate revisions and surprises
/// (PIQ 05, Domain 7 - Earnings Intelligence).
/// </summary>
public class EarningsIntelligence
{
    /// <summary>Scheduled or reported earnings date.</summary>
    public DateTime EarningsDate { get; set; }

    /// <summary>Consensus earnings per share estimate ahead of the release.</summary>
    public decimal EPSEstimate { get; set; }

    /// <summary>Reported earnings per share.</summary>
    public decimal EPSActual { get; set; }

    /// <summary>Absolute difference between actual and estimate.</summary>
    public decimal Difference { get; set; }

    /// <summary>Surprise expressed as a percentage of the estimate.</summary>
    public decimal SurprisePercent { get; set; }

    /// <summary>Count of upward estimate revisions in the trailing window.</summary>
    public int UpwardRevisions { get; set; }

    /// <summary>Count of downward estimate revisions in the trailing window.</summary>
    public int DownwardRevisions { get; set; }
}
