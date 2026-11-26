using PIQ.Domain.Analytics;

namespace PIQ.Client.Shared;

/// <summary>
/// One recorded return attribution, exactly as <c>GET /api/opportunities/{id}/attribution</c> returns it
/// (<c>WI-0027</c>, read by <c>WI-0037</c>). Every percentage is a number the platform's attribution calculation
/// recorded; the client charts it and never recomputes a component, a total or a risk-adjusted ratio
/// (<c>DEC-035</c>, <c>DEC-044</c>).
/// </summary>
/// <param name="MeasurementDate">Session the attribution was measured to.</param>
/// <param name="Strategy">How the position is built, as the platform resolved it from the recorded contracts.</param>
/// <param name="CapitalGainReturn">Recorded return from price change, in percent.</param>
/// <param name="PremiumIncomeReturn">Recorded return from option premium, in percent.</param>
/// <param name="DividendReturn">Recorded return from dividends, in percent.</param>
/// <param name="TotalReturn">The platform's recorded total, in percent.</param>
/// <param name="SharpeRatio">Recorded risk-adjusted ratio, or <c>null</c> when the window could not define one.</param>
/// <param name="MaxDrawdown">Recorded largest peak-to-trough decline, as a positive percent.</param>
/// <param name="ComponentsReconcile">Whether the platform recorded the parts as adding up to the total.</param>
/// <param name="Rationale">The platform's explanation of the decomposition.</param>
/// <param name="Evidence">The recorded inputs the attribution was derived from.</param>
public sealed record RecordedAttribution(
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

/// <summary>
/// What an opportunity's return has been attributed to, and how it got there: the latest recorded decomposition and
/// the recorded history behind it. An opportunity with no attribution carries no numbers at all, never zeros.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Latest">The most recent recorded attribution, absent when none was recorded.</param>
/// <param name="History">Recorded attributions, newest measurement first.</param>
public sealed record PerformanceAttributionState(
    Guid OpportunityId,
    string Symbol,
    RecordedAttribution? Latest,
    IReadOnlyList<RecordedAttribution> History);

/// <summary>
/// One recorded option contract, exactly as <c>GET /api/opportunities/{id}/option-chain</c> returns it
/// (<c>WI-0038</c>). The implied volatility and the five Greeks are the columns the options ingestion path wrote; the
/// client plots them and prices nothing (<c>DEC-035</c>).
/// </summary>
/// <param name="ContractId">Provider or internally assigned contract identifier.</param>
/// <param name="OptionType">Recorded option type ("Call" or "Put"), as stored.</param>
/// <param name="Strike">Recorded strike price.</param>
/// <param name="ExpirationDate">Recorded contract expiration.</param>
/// <param name="Bid">Recorded bid premium.</param>
/// <param name="Ask">Recorded ask premium.</param>
/// <param name="LastPrice">Recorded last traded premium.</param>
/// <param name="Volume">Recorded contracts traded in the session.</param>
/// <param name="OpenInterest">Recorded open interest.</param>
/// <param name="ImpliedVolatility">Recorded implied volatility.</param>
/// <param name="Delta">Recorded delta.</param>
/// <param name="Gamma">Recorded gamma.</param>
/// <param name="Theta">Recorded theta.</param>
/// <param name="Vega">Recorded vega.</param>
/// <param name="Rho">Recorded rho.</param>
public sealed record RecordedOptionContract(
    string ContractId,
    string OptionType,
    decimal Strike,
    DateTime ExpirationDate,
    decimal Bid,
    decimal Ask,
    decimal LastPrice,
    long Volume,
    long OpenInterest,
    decimal ImpliedVolatility,
    decimal Delta,
    decimal Gamma,
    decimal Theta,
    decimal Vega,
    decimal Rho);

/// <summary>
/// The recorded option chain of one opportunity, with the count beside the rows and, when it is empty, the platform's
/// own note explaining that no contract is recorded (<c>DEC-044</c>).
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="TotalRecordedContracts">Contracts recorded for the opportunity.</param>
/// <param name="Contracts">The recorded contracts, ordered by expiration, then strike, then option type.</param>
/// <param name="Note">The platform's reason the chain is empty, or <c>null</c> when contracts were returned.</param>
public sealed record OpportunityOptionChain(
    Guid OpportunityId,
    string Symbol,
    int TotalRecordedContracts,
    IReadOnlyList<RecordedOptionContract> Contracts,
    string? Note);
