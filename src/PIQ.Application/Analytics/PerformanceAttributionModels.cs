using PIQ.Domain.Analytics;

namespace PIQ.Application.Analytics;

/// <summary>The decomposition of one position's recorded return (WI-0027).</summary>
/// <param name="MeasurementDate">Session the attribution was measured to.</param>
/// <param name="Strategy">How the position is built, resolved from the recorded contracts.</param>
/// <param name="CapitalGainReturn">Return from price change, in percent of the entry price.</param>
/// <param name="PremiumIncomeReturn">Return from option premium written, in percent of the entry price.</param>
/// <param name="DividendReturn">Return from dividends paid inside the window, in percent of the entry price.</param>
/// <param name="TotalReturn">The three components summed, in percent of the entry price.</param>
/// <param name="SharpeRatio">Annualised risk-adjusted efficiency, or <c>null</c> when the window cannot define one.</param>
/// <param name="MaxDrawdown">Largest peak-to-trough decline of the window, as a positive percent.</param>
/// <param name="ComponentsReconcile">Whether the parts add up to the total.</param>
/// <param name="Rationale">Explanation produced by the same calculation.</param>
/// <param name="Evidence">The recorded inputs the attribution was derived from.</param>
public sealed record PerformanceAttributionModel(
    DateTime MeasurementDate,
    PositionStrategy Strategy,
    decimal CapitalGainReturn,
    decimal PremiumIncomeReturn,
    decimal DividendReturn,
    decimal TotalReturn,
    decimal? SharpeRatio,
    decimal MaxDrawdown,
    bool ComponentsReconcile,
    string Rationale,
    IReadOnlyList<string> Evidence);

/// <summary>What an opportunity's return has been attributed to, and how it got there.</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Latest">The most recent recorded attribution, if any.</param>
/// <param name="History">Recorded attributions, newest measurement first.</param>
public sealed record PerformanceAttributionStateModel(
    Guid OpportunityId,
    string Symbol,
    PerformanceAttributionModel? Latest,
    IReadOnlyList<PerformanceAttributionModel> History);

/// <summary>What happened when an attribution was requested.</summary>
public enum PerformanceAttributionOutcome
{
    /// <summary>The attribution was computed and recorded.</summary>
    Attributed,

    /// <summary>No opportunity exists with that identifier.</summary>
    NotFound,

    /// <summary>The recorded window was too short to attribute a return, so nothing was recorded.</summary>
    NotAttributable,
}

/// <summary>Result of an attribution request.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Attribution">The recorded attribution when one was produced.</param>
/// <param name="Explanation">Why nothing was recorded, when nothing was.</param>
public sealed record PerformanceAttributionOperationResult(
    PerformanceAttributionOutcome Outcome,
    PerformanceAttributionModel? Attribution,
    string? Explanation);
