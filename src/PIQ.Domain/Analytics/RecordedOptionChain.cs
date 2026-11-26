using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The option contracts recorded against one opportunity (<c>WI-0038</c>). The contracts are the rows the options
/// ingestion path wrote — strike, expiration, implied volatility and the five Greeks — and nothing here is derived:
/// a volatility surface or a Greeks heatmap plots these values, it does not produce them (<c>DEC-035</c>).
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Contracts">The recorded contracts, ordered by expiration, then strike, then option type.</param>
public sealed record RecordedOptionChain(
    Guid OpportunityId,
    string Symbol,
    IReadOnlyList<OptionContract> Contracts);
