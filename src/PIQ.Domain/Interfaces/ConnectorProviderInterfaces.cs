using PIQ.Domain.Connectors;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Base contract every provider connector publishes: its capability profile. Application services
/// depend on the specialised interfaces below and on this profile, never on a concrete connector, so a
/// provider swap is a composition-root change (PIQ 07 §1, `AGENTS.md` §2.3).
/// </summary>
public interface IConnectorProvider
{
    /// <summary>What this connector can deliver, at what freshness, under what quota and entitlement.</summary>
    ProviderCapabilityProfile Profile { get; }

    /// <summary>
    /// Whether the connector has the configuration it needs to run (an API key, a contact agent, a feed
    /// list). An unconfigured connector is disabled explicitly and logged, never left to collect nothing
    /// silently (PIQ 07 §6).
    /// </summary>
    bool IsConfigured => true;
}

/// <summary>
/// Market data connector (quotes, end-of-day bars, security identity). Implementations return the raw
/// provider payload with provenance; mapping to canonical entities is the normalizer's job.
/// </summary>
public interface IMarketDataProvider : IConnectorProvider
{
    /// <summary>Retrieves the daily price series for a security.</summary>
    /// <param name="request">Series window and adjustment preference.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Raw provider payload carrying the bars.</returns>
    Task<ProviderResponse> GetDailyBarsAsync(TradeBarRequest request, CancellationToken cancellationToken = default);

    /// <summary>Retrieves the current market snapshot for a security.</summary>
    /// <param name="lookup">Security to retrieve.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Raw provider payload carrying the quote.</returns>
    Task<ProviderResponse> GetMarketStatisticsAsync(SecurityLookup lookup, CancellationToken cancellationToken = default);

    /// <summary>Retrieves the security identity and classification for a symbol.</summary>
    /// <param name="lookup">Security to retrieve.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Raw provider payload carrying the profile.</returns>
    Task<ProviderResponse> GetSecurityIdentityAsync(SecurityLookup lookup, CancellationToken cancellationToken = default);
}

/// <summary>
/// Financial statement and filing connector. Implementations return the raw provider dataset (XBRL
/// company facts, filing index, segment instance) with provenance.
/// </summary>
public interface IFinancialDataProvider : IConnectorProvider
{
    /// <summary>Retrieves statement periods for a security.</summary>
    /// <param name="request">Security, accepted forms and earliest period.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Raw provider payload carrying the statement dataset.</returns>
    Task<ProviderResponse> GetFinancialStatementsAsync(
        FinancialStatementRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the segment breakdown for the most recent statement period.</summary>
    /// <param name="request">Security and accepted forms.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Raw provider payload carrying the segment dataset.</returns>
    Task<ProviderResponse> GetSegmentPerformanceAsync(
        FinancialStatementRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves corporate action and event notices.</summary>
    /// <param name="request">Security and event window.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Raw provider payload carrying the filings index.</returns>
    Task<ProviderResponse> GetCorporateActionsAsync(
        CorporateActionRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// News connector. Implementations return the raw feed payload (JSON or RSS/Atom XML) with provenance.
/// </summary>
public interface INewsProvider : IConnectorProvider
{
    /// <summary>
    /// Named feeds this provider publishes, when it aggregates several. Empty means the provider serves one
    /// implicit stream. Callers iterate feeds rather than guessing a vendor's catalogue.
    /// </summary>
    IReadOnlyList<string> Feeds => [];

    /// <summary>Retrieves a news stream.</summary>
    /// <param name="request">Symbols, window and item cap.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Raw provider payload carrying the articles.</returns>
    Task<ProviderResponse> GetNewsAsync(NewsRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Macroeconomic connector. Implementations return the raw series payload with provenance; macro
/// observations land in the canonical model as industry events.
/// </summary>
public interface IMacroDataProvider : IConnectorProvider
{
    /// <summary>Retrieves one or more macroeconomic series.</summary>
    /// <param name="request">Series identifiers and observation window.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Raw provider payload carrying the observations.</returns>
    Task<ProviderResponse> GetSeriesAsync(MacroSeriesRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Capability router over the registered connectors. Callers ask for a category and a capability; the
/// registry answers with a connector, so no consumer ever names a vendor (PIQ 07 §3).
/// </summary>
public interface IConnectorProviderRegistry
{
    /// <summary>Every registered profile, in registration order.</summary>
    IReadOnlyList<ProviderCapabilityProfile> Profiles { get; }

    /// <summary>
    /// Every registered connector — configured or not — so startup can report a disabled capability
    /// explicitly instead of leaving a silently empty category (PIQ 07 §6).
    /// </summary>
    IReadOnlyList<ConnectorAvailability> Availability { get; }

    /// <summary>Finds a connector of the requested contract that declares the required capability.</summary>
    /// <typeparam name="TProvider">Connector contract to resolve, for example <see cref="IMarketDataProvider"/>.</typeparam>
    /// <param name="category">Category the caller needs.</param>
    /// <param name="capability">Capability the caller needs.</param>
    /// <returns>The first matching connector, or <c>null</c> when no provider can serve the request.</returns>
    TProvider? Resolve<TProvider>(DataCategory category, ProviderCapability capability)
        where TProvider : class, IConnectorProvider;

    /// <summary>Finds every connector of the requested contract for a category, in registration order.</summary>
    /// <typeparam name="TProvider">Connector contract to resolve.</typeparam>
    /// <param name="category">Category the caller needs.</param>
    /// <returns>The matching connectors; empty when none is registered.</returns>
    IReadOnlyList<TProvider> ResolveAll<TProvider>(DataCategory category)
        where TProvider : class, IConnectorProvider;
}

/// <summary>
/// Option chains (<c>WAVE-5.2</c>, <c>WI-0301</c>): a listed chain of calls and puts for one underlying, on the same capability
/// router as every other provider contract so no consumer names a vendor.
/// </summary>
public interface IOptionChainProvider : IConnectorProvider
{
    /// <summary>Retrieves a listed option chain.</summary>
    /// <param name="request">Underlying and optional expiry.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Raw provider payload carrying the chain.</returns>
    Task<ProviderResponse> GetOptionChainAsync(OptionChainRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// A news provider that can be asked about **one symbol** (<c>WAVE-3.33</c>, <c>WI-0215</c>): the same request carries the ticker, and
/// the payload names it, so the rows can be recorded against the opportunity. A provider that publishes only a general feed does not
/// implement this, and a scheduled fan-out simply skips it.
/// </summary>
public interface ICompanyNewsProvider : INewsProvider
{
}