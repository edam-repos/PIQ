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

    /// <summary>
    /// How the position was built when the attribution was measured (<see cref="PIQ.Domain.Analytics.PositionStrategy"/>
    /// as its name), so a recorded decomposition still says where its premium came from (DEC-044).
    /// </summary>
    public string Strategy { get; set; } = string.Empty;

    /// <summary>Return attributable to capital appreciation.</summary>
    public decimal CapitalGainReturn { get; set; }

    /// <summary>Return attributable to option premium income.</summary>
    public decimal PremiumIncomeReturn { get; set; }

    /// <summary>Return attributable to dividend income.</summary>
    public decimal DividendReturn { get; set; }

    /// <summary>Total return across all sources.</summary>
    public decimal TotalReturn { get; set; }

    /// <summary>
    /// Annualised risk-adjusted efficiency, or <c>null</c> when the recorded window cannot define one — a series that
    /// never moved has no dispersion to divide by, and zero would claim a measured flat return (DEC-045).
    /// </summary>
    public decimal? SharpeRatio { get; set; }

    /// <summary>Largest peak-to-trough decline over the measurement window.</summary>
    public decimal MaxDrawdown { get; set; }
}
