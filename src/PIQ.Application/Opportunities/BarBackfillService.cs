using Microsoft.Extensions.Logging;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Opportunities;

/// <summary>
/// One calendar year of a backfill (<c>WAVE-3.28</c>, <c>DEC-152</c>): the request window it asked for and the rows it wrote. A
/// year that was refused carries the provider's reason and zero rows, so the answer never hides which part of the range is
/// missing.
/// </summary>
/// <param name="Year">Calendar year the window belongs to.</param>
/// <param name="From">First session date requested.</param>
/// <param name="To">Last session date requested.</param>
/// <param name="Rows">Canonical bar rows the year contributed.</param>
/// <param name="Refusal">The provider's reason when the year was refused.</param>
public sealed record BarBackfillYear(int Year, DateOnly From, DateOnly To, int Rows, string? Refusal = null);

/// <summary>
/// What one backfill wrote (<c>DEC-152</c>): the rows in total, the rows and window of each calendar year, and the years the
/// provider refused.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Authoritative ticker symbol.</param>
/// <param name="Years">Requested span in years, after clamping.</param>
/// <param name="RowsWritten">Rows written across every year.</param>
/// <param name="PerYear">Per-year detail, oldest first.</param>
/// <param name="Refused">One reason per refused year.</param>
public sealed record BarBackfillResult(
    Guid OpportunityId,
    string Symbol,
    int Years,
    int RowsWritten,
    IReadOnlyList<BarBackfillYear> PerYear,
    IReadOnlyList<string> Refused);

/// <summary>
/// Reads years of daily history for one tracked ticker from the provider that already declares a backfill capability, one
/// calendar year at a time (<c>DEC-152</c>). Chunking keeps a refusal to one year, keeps the request count visible to a free
/// tier, and lets each year's rows be reported.
/// </summary>
public interface IBarBackfillService
{
    /// <summary>Backfills one ticker's history.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="years">Span in years, clamped to <see cref="BarBackfillService.MinimumYears"/>..<see cref="BarBackfillService.MaximumYears"/>.</param>
    /// <param name="actor">Principal the ingestion provenance names.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What was written, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<BarBackfillResult?> BackfillAsync(
        Guid opportunityId,
        int years,
        string actor,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default backfill service: resolves the provider by capability, never by vendor, asks for one calendar year per call, and
/// hands every payload to <see cref="ICanonicalIngestionService"/> — so ingestion remains the only hand that writes a bar
/// (<c>DEC-030</c>, <c>DEC-152</c> point 4).
/// </summary>
public sealed class BarBackfillService : IBarBackfillService
{
    /// <summary>Smallest span a backfill accepts.</summary>
    public const int MinimumYears = 1;

    /// <summary>Largest span a backfill accepts, so one request cannot ask for a decade by accident.</summary>
    public const int MaximumYears = 10;

    /// <summary>Span used when the caller does not choose one.</summary>
    public const int DefaultYears = 5;

    private readonly IOpportunityRepository _opportunities;
    private readonly IConnectorProviderRegistry _registry;
    private readonly ICanonicalIngestionService _ingestion;
    private readonly IRefreshPolicy _policy;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<BarBackfillService> _logger;

    /// <summary>Creates the service.</summary>
    /// <param name="opportunities">Read side, for the symbol the provider is asked about.</param>
    /// <param name="registry">Capability router over the configured connectors.</param>
    /// <param name="ingestion">The single write path.</param>
    /// <param name="policy">Tier budget that decides how much history may be read now (DEC-154).</param>
    /// <param name="timeProvider">Clock for the last window.</param>
    /// <param name="logger">Logger for refused years.</param>
    public BarBackfillService(
        IOpportunityRepository opportunities,
        IConnectorProviderRegistry registry,
        ICanonicalIngestionService ingestion,
        IRefreshPolicy policy,
        TimeProvider timeProvider,
        ILogger<BarBackfillService> logger)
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

    /// <summary>
    /// The calendar-year windows a span covers, oldest first, ending at <paramref name="today"/> (<c>DEC-152</c> point 2). The
    /// current year stops today rather than at its last day, so the request never asks the provider for a future session.
    /// </summary>
    /// <param name="today">The session date the span ends on.</param>
    /// <param name="years">Requested span, clamped.</param>
    /// <returns>One window per calendar year.</returns>
    public static IReadOnlyList<BarBackfillYear> Windows(DateOnly today, int years)
    {
        var span = Math.Clamp(years <= 0 ? DefaultYears : years, MinimumYears, MaximumYears);
        var firstYear = today.Year - span + 1;

        return Enumerable.Range(firstYear, span)
            .Select(year => new BarBackfillYear(
                year,
                new DateOnly(year, 1, 1),
                year == today.Year ? today : new DateOnly(year, 12, 31),
                0))
            .ToArray();
    }

    /// <inheritdoc />
    public async Task<BarBackfillResult?> BackfillAsync(
        Guid opportunityId,
        int years,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _opportunities.FindByIdAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        var symbol = opportunity.Identity.Symbol;
        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var windows = Windows(today, years);

        // The provenance names who asked for the history, in the same carrier onboarding and refresh use (DEC-144).
        var jobId = $"backfill:{Sanitise(actor)}";

        // One year is one call, so the budget is asked for the whole span up front (DEC-154): a ten-year request on a tier
        // that allows ten calls a day is a question the platform can answer before it asks a provider.
        var decision = await _policy.DecideAsync(windows.Count, cancellationToken).ConfigureAwait(false);

        if (!decision.Allowed)
        {
            return new BarBackfillResult(
                opportunityId,
                symbol,
                windows.Count,
                0,
                windows,
                [decision.Reason ?? "the refresh budget is spent."]);
        }

        var provider = _registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.Backfill)
                       ?? _registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.Adjusted);

        if (provider is null)
        {
            var absence = "No market-data provider on this host declares a backfill capability, so no history could be read.";

            return new BarBackfillResult(
                opportunityId,
                symbol,
                windows.Count,
                0,
                windows,
                [absence]);
        }

        var written = new List<BarBackfillYear>(windows.Count);
        var refused = new List<string>();

        foreach (var window in windows)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var payload = await provider
                    .GetDailyBarsAsync(new TradeBarRequest(new SecurityLookup(symbol), window.From, window.To), cancellationToken)
                    .ConfigureAwait(false);

                var result = await _ingestion
                    .IngestAsync(new IngestionRequest(payload, opportunityId, jobId), cancellationToken)
                    .ConfigureAwait(false);

                written.Add(window with { Rows = result.CanonicalRowsInserted + result.CanonicalRowsUpdated });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Backfilling {Year} for {OpportunityId} was refused", window.Year, opportunityId);

                var reason = $"{window.Year} was refused: {exception.Message}";
                refused.Add(reason);
                written.Add(window with { Refusal = reason });
            }
        }

        return new BarBackfillResult(
            opportunityId,
            symbol,
            windows.Count,
            written.Sum(year => year.Rows),
            written,
            refused);
    }

    private static string Sanitise(string actor) => string.IsNullOrWhiteSpace(actor)
        ? "unknown"
        : actor.Trim().Length <= 64
            ? actor.Trim()
            : actor.Trim()[..64];
}
