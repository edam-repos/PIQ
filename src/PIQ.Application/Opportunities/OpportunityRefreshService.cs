using Microsoft.Extensions.Logging;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Opportunities;

/// <summary>
/// What one refresh wrote for a ticker (<c>WAVE-3.27</c>, <c>DEC-151</c>): the canonical rows each source contributed, and the
/// sources that were not configured or were refused. An unconfigured provider is a stated absence, not a failed refresh —
/// the platform records what it could not ask for rather than claiming it asked.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Authoritative ticker symbol.</param>
/// <param name="ProfileRows">Rows the security profile contributed.</param>
/// <param name="StatisticsRows">Rows the market snapshot contributed.</param>
/// <param name="BarRows">Rows the daily series contributed.</param>
/// <param name="StatementRows">Rows the reported statement periods contributed.</param>
/// <param name="SegmentRows">Rows the segment breakdown contributed.</param>
/// <param name="NewsRows">Rows the company news contributed (WI-0214).</param>
/// <param name="Refused">Sources that were not configured or refused, with the provider's reason.</param>
public sealed record OpportunityRefreshResult(
    Guid OpportunityId,
    string Symbol,
    int ProfileRows,
    int StatisticsRows,
    int BarRows,
    int StatementRows,
    int SegmentRows,
    int NewsRows,
    IReadOnlyList<string> Refused);

/// <summary>What one filings re-capture wrote (<c>WAVE-3.50</c>, <c>WI-0231</c>).</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker whose filing index was re-captured.</param>
/// <param name="RowsWritten">Filing rows the ingestion accepted.</param>
/// <param name="Refused">Providers or steps the host could not serve, named rather than swallowed.</param>
public sealed record FilingsRefreshResult(
    Guid OpportunityId,
    string Symbol,
    int RowsWritten,
    IReadOnlyList<string> Refused);

/// <summary>
/// Fills one tracked ticker's record from the configured providers (<c>WAVE-3.27</c>, <c>DEC-151</c>): the profile and market
/// statistics, 90 days of daily bars, the reported statement periods and the segment breakdown, each handed to the single
/// ingestion path. It exists because the hosted group runs no scheduler and onboarding reads only the identity and the bars,
/// so a ticker would otherwise stay a bare quote with no reported facts to analyse.
/// </summary>
public interface IOpportunityRefreshService
{
    /// <summary>Refreshes one tracked ticker.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="actor">Principal the ingestion provenance names.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What was written, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<OpportunityRefreshResult?> RefreshAsync(
        Guid opportunityId,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Re-captures one ticker's filing index (<c>WAVE-3.50</c>, <c>WI-0231</c>). The refresh above fills prices and statements; a
    /// filing's items and its SEC address only arrive with the filing index, which the hosted group would otherwise capture once and
    /// never again. Re-capturing the last 90 days lets an event row gain the items it covers and a link to the filing.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="actor">Principal the ingestion provenance names.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What was written, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<FilingsRefreshResult?> RefreshFilingsAsync(
        Guid opportunityId,
        string actor,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default refresh service: it resolves the providers by capability, never by vendor, and hands every payload to
/// <see cref="ICanonicalIngestionService"/> — so ingestion remains the only hand that writes a canonical row
/// (<c>DEC-030</c>, <c>DEC-151</c> point 5).
/// </summary>
public sealed class OpportunityRefreshService : IOpportunityRefreshService
{
    private const int BarBackfillDays = 90;

    private readonly IOpportunityRepository _opportunities;
    private readonly IConnectorProviderRegistry _registry;
    private readonly ICanonicalIngestionService _ingestion;
    private readonly IRefreshPolicy _policy;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OpportunityRefreshService> _logger;

    /// <summary>Creates the service.</summary>
    /// <param name="opportunities">Read side, for the symbol the providers are asked about.</param>
    /// <param name="registry">Capability router over the configured connectors.</param>
    /// <param name="ingestion">The single write path.</param>
    /// <param name="policy">Tier budget that decides whether the refresh may call a provider at all (DEC-154).</param>
    /// <param name="timeProvider">Clock for the bar window.</param>
    /// <param name="logger">Logger for refusals and provider failures.</param>
    public OpportunityRefreshService(
        IOpportunityRepository opportunities,
        IConnectorProviderRegistry registry,
        ICanonicalIngestionService ingestion,
        IRefreshPolicy policy,
        TimeProvider timeProvider,
        ILogger<OpportunityRefreshService> logger)
    {
        ArgumentNullException.ThrowIfNull(opportunities);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(ingestion);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _opportunities = opportunities;
        _registry = registry;
        _ingestion = ingestion;
        _policy = policy;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<OpportunityRefreshResult?> RefreshAsync(
        Guid opportunityId,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _opportunities.FindByIdAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        var symbol = opportunity.Identity.Symbol;
        var lookup = new SecurityLookup(symbol);

        // A free tier is a budget, not a surprise (DEC-154): the answer names the tier, the ceiling and the next window rather
        // than letting the provider return a 429 with no explanation.
        var decision = await _policy.DecideAsync(1, cancellationToken).ConfigureAwait(false);

        if (!decision.Allowed)
        {
            return new OpportunityRefreshResult(opportunityId, symbol, 0, 0, 0, 0, 0, 0, [decision.Reason ?? "the refresh budget is spent."]);
        }

        // The provenance names who asked for the record, in the same carrier onboarding uses (DEC-144).
        var jobId = $"refresh:{Sanitise(actor)}";
        var refused = new List<string>();

        var profileRows = 0;
        var statisticsRows = 0;
        var barRows = 0;

        var market = _registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.Delayed)
                     ?? _registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.RealTime);

        if (market is null)
        {
            refused.Add("No market-data provider is configured on this host.");
        }
        else
        {
            profileRows = await IngestAsync(
                    () => market.GetSecurityIdentityAsync(lookup, cancellationToken),
                    opportunityId,
                    jobId,
                    refused,
                    "the security profile",
                    cancellationToken)
                .ConfigureAwait(false);

            // The snapshot is best asked of every configured market provider in turn: one rate-limited source must not leave
            // the snapshot empty while another can serve it (DEC-151 point 3, WI-0208).
            foreach (var snapshotProvider in _registry.ResolveAll<IMarketDataProvider>(DataCategory.MarketData))
            {
                statisticsRows = await IngestAsync(
                        () => snapshotProvider.GetMarketStatisticsAsync(lookup, cancellationToken),
                        opportunityId,
                        jobId,
                        refused,
                        $"the market snapshot from {snapshotProvider.Profile.DisplayName}",
                        cancellationToken)
                    .ConfigureAwait(false);

                if (statisticsRows > 0)
                {
                    break;
                }
            }

            if (statisticsRows == 0 && !refused.Any(reason => reason.Contains("market snapshot", StringComparison.Ordinal)))
            {
                refused.Add("the market snapshot was not served: no configured market-data provider returned one.");
            }

            if (market.Profile.Supports(ProviderCapability.Adjusted))
            {
                var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
                var from = today.AddDays(-BarBackfillDays);

                barRows = await IngestAsync(
                        () => market.GetDailyBarsAsync(new TradeBarRequest(lookup, from, today), cancellationToken),
                        opportunityId,
                        jobId,
                        refused,
                        "the daily series",
                        cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                refused.Add("The configured market-data provider does not serve an adjusted daily series.");
            }
        }

        var statementRows = 0;
        var segmentRows = 0;

        var financial = _registry
            .ResolveAll<IFinancialDataProvider>(DataCategory.FinancialStatements)
            .FirstOrDefault();

        if (financial is null)
        {
            refused.Add("No financial-statement provider is configured on this host.");
        }
        else
        {
            var request = new FinancialStatementRequest(lookup, ["10-K", "10-Q"]);

            statementRows = await IngestAsync(
                    () => financial.GetFinancialStatementsAsync(request, cancellationToken),
                    opportunityId,
                    jobId,
                    refused,
                    "the reported statement periods",
                    cancellationToken)
                .ConfigureAwait(false);

            segmentRows = await IngestAsync(
                    () => financial.GetSegmentPerformanceAsync(request, cancellationToken),
                    opportunityId,
                    jobId,
                    refused,
                    "the segment breakdown",
                    cancellationToken)
                .ConfigureAwait(false);
        }

        // Company news is per symbol: the request carries the ticker, so a provider that serves it can be asked, and a
        // provider that does not (RSS) simply is not resolved (WI-0214, DEC-157).
        var newsRows = 0;
        var news = _registry.ResolveAll<INewsProvider>(DataCategory.News).FirstOrDefault();

        if (news is null)
        {
            refused.Add("No news provider that serves company news is configured on this host.");
        }
        else
        {
            newsRows = await IngestAsync(
                    () => news.GetNewsAsync(
                        new NewsRequest([symbol], _timeProvider.GetUtcNow().AddDays(-7), 20),
                        cancellationToken),
                    opportunityId,
                    jobId,
                    refused,
                    "the company news",
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return new OpportunityRefreshResult(
            opportunityId,
            symbol,
            profileRows,
            statisticsRows,
            barRows,
            statementRows,
            segmentRows,
            newsRows,
            refused);
    }

    /// <inheritdoc />
    public async Task<FilingsRefreshResult?> RefreshFilingsAsync(
        Guid opportunityId,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _opportunities.FindByIdAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        var symbol = opportunity.Identity.Symbol;
        var refused = new List<string>();

        var decision = await _policy.DecideAsync(1, cancellationToken).ConfigureAwait(false);

        if (!decision.Allowed)
        {
            return new FilingsRefreshResult(opportunityId, symbol, 0, [decision.Reason ?? "the refresh budget is spent."]);
        }

        // The registry is asked the way the scheduled EOD job asks it: by data category, first provider that serves it. A filing
        // index belongs to the financial connector, and the platform resolves providers by what they serve, never by vendor.
        var financial = _registry
            .ResolveAll<IFinancialDataProvider>(DataCategory.Filings)
            .FirstOrDefault();

        if (financial is null)
        {
            return new FilingsRefreshResult(
                opportunityId,
                symbol,
                0,
                ["No provider that serves the filing index is configured on this host."]);
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var rows = await IngestAsync(
                () => financial.GetCorporateActionsAsync(
                    new CorporateActionRequest(new SecurityLookup(symbol), today.AddDays(-90), today),
                    cancellationToken),
                opportunityId,
                $"filings:{Sanitise(actor)}",
                refused,
                "the filing index",
                cancellationToken)
            .ConfigureAwait(false);

        return new FilingsRefreshResult(opportunityId, symbol, rows, refused);
    }

    private async Task<int> IngestAsync(
        Func<Task<ProviderResponse>> fetch,
        Guid opportunityId,
        string jobId,
        List<string> refused,
        string what,
        CancellationToken cancellationToken)
    {
        try
        {
            var payload = await fetch().ConfigureAwait(false);

            var result = await _ingestion
                .IngestAsync(new IngestionRequest(payload, opportunityId, jobId), cancellationToken)
                .ConfigureAwait(false);

            return result.CanonicalRowsInserted + result.CanonicalRowsUpdated;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Refreshing {What} for {OpportunityId} was refused", what, opportunityId);
            refused.Add($"{what} was refused: {exception.Message}");

            return 0;
        }
    }

    private static string Sanitise(string actor) => string.IsNullOrWhiteSpace(actor)
        ? "unknown"
        : actor.Trim().Length <= 64
            ? actor.Trim()
            : actor.Trim()[..64];
}
