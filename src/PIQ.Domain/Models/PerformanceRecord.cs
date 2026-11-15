namespace PIQ.Domain.Models;

/// <summary>
/// Total return performance attribution (PIQ 05, Domain 15 - Performance Attribution).
/// Decomposes value creation into capital appreciation, option premium income, dividends and
/// risk-adjusted efficiency across the position lifecycle.
/// </summary>
public class PerformanceRecord
{
    /// <summary>Date the performance measurement applies to.</summary>
    public DateTime MeasurementDate { get; set; }

    /// <summary>Return attributable to capital appreciation.</summary>
    public decimal CapitalGainReturn { get; set; }

    /// <summary>Return attributable to option premium income.</summary>
    public decimal PremiumIncomeReturn { get; set; }

    /// <summary>Return attributable to dividend income.</summary>
    public decimal DividendReturn { get; set; }

    /// <summary>Total return across all sources.</summary>
    public decimal TotalReturn { get; set; }

    /// <summary>Risk-adjusted efficiency measure.</summary>
    public decimal SharpeRatio { get; set; }

    /// <summary>Largest peak-to-trough decline over the measurement window.</summary>
    public decimal MaxDrawdown { get; set; }
}
