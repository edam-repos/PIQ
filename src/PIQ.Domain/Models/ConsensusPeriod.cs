namespace PIQ.Domain.Models;

/// <summary>
/// Analyst consensus, estimate ranges and realized actuals for a forecast period
/// (PIQ 05, Domain 6 - Consensus, Estimates &amp; Forecasts). Expectations are kept separate from
/// facts so variance can be measured on realization.
/// </summary>
public class ConsensusPeriod
{
    /// <summary>Period the forecast applies to.</summary>
    public DateTime ForecastPeriod { get; set; }

    /// <summary>Number of analysts contributing to the consensus.</summary>
    public int AnalystCount { get; set; }

    /// <summary>Consensus revenue estimate.</summary>
    public decimal RevenueEstimate { get; set; }

    /// <summary>Lowest revenue estimate in the range.</summary>
    public decimal RevenueLowEstimate { get; set; }

    /// <summary>Highest revenue estimate in the range.</summary>
    public decimal RevenueHighEstimate { get; set; }

    /// <summary>Consensus earnings per share estimate.</summary>
    public decimal EPSEstimate { get; set; }

    /// <summary>Lowest earnings per share estimate in the range.</summary>
    public decimal EPSLowEstimate { get; set; }

    /// <summary>Highest earnings per share estimate in the range.</summary>
    public decimal EPSHighEstimate { get; set; }

    /// <summary>Actual reported revenue once the period closes.</summary>
    public decimal ActualRevenue { get; set; }

    /// <summary>Actual reported earnings per share once the period closes.</summary>
    public decimal ActualEPS { get; set; }

    /// <summary>Revenue surprise as a percentage of consensus.</summary>
    public decimal RevenueSurprisePercent { get; set; }

    /// <summary>Earnings per share surprise as a percentage of consensus.</summary>
    public decimal EPSSurprisePercent { get; set; }
}
