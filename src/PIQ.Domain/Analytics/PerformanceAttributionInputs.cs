using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// Everything the return-attribution calculation may read for one opportunity: the recorded bar series and the
/// option contracts that were written against it (WI-0027).
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Bars">Recorded daily bars, oldest first.</param>
/// <param name="Contracts">Recorded option contracts.</param>
public sealed record PerformanceAttributionInputs(
    Guid OpportunityId,
    string Symbol,
    IReadOnlyList<TradeBar> Bars,
    IReadOnlyList<OptionContract> Contracts);
