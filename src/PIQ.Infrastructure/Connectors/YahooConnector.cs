using System.Globalization;
using System.Net;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.Infrastructure.Connectors;

/// <summary>
/// Yahoo Finance connector: end-of-day price series, quote snapshots and ticker classification from the
/// public chart, quote and search endpoints. Yahoo is the fallback market-data source when a free API key
/// is absent, which is why its profile declares delayed (not real-time) data and a backfill capability
/// (PIQ 07 §3, §6).
/// </summary>
public sealed class YahooConnector : ConnectorProviderBase, IMarketDataProvider, IOptionChainProvider
{
    /// <summary>Provider identifier recorded in provenance.</summary>
    public const string ProviderId = "yahoo";

    /// <inheritdoc />
    public override ProviderCapabilityProfile Profile { get; } = new()
    {
        ProviderId = ProviderId,
        DisplayName = "Yahoo Finance",
        Categories = [DataCategory.MarketData],
        Mode = ProviderMode.Active,
        Capabilities = ProviderCapability.Delayed
            | ProviderCapability.Indicative
            | ProviderCapability.Adjusted
            | ProviderCapability.Backfill,
        Freshness = ProviderFreshness.Delayed15Minutes,
        Feed = "chart-v8 + quote-v7 + options-v7 + search-v1",
        TermsVersion = "yahoo-public-terms-2026-11",
        Quota = ProviderQuota.Unlimited,
        Entitlement = ProviderEntitlement.Free,
        Datasets =
        [
            ProviderDatasets.YahooDailyBars,
            ProviderDatasets.YahooQuote,
            ProviderDatasets.YahooTickerProfile,
            ProviderDatasets.YahooOptionChain,
        ],
    };

    /// <summary>Creates the connector.</summary>
    /// <param name="options">Connector configuration.</param>
    /// <param name="httpClient">Provider transport.</param>
    /// <param name="timeProvider">Clock for retrieval instants.</param>
    public YahooConnector(
        ConnectorOptions options,
        IProviderHttpClient httpClient,
        TimeProvider timeProvider)
        : base(options, httpClient, timeProvider)
    {
    }

    /// <inheritdoc />
    public async Task<ProviderResponse> GetDailyBarsAsync(
        TradeBarRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!request.Security.IsValid)
        {
            throw new ArgumentException("A security symbol is required to request daily bars.", nameof(request));
        }

        var symbol = request.Security.Symbol.Trim().ToUpperInvariant();
        var from = new DateTimeOffset(request.From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var to = new DateTimeOffset(request.To.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));

        var uri = string.Create(
            CultureInfo.InvariantCulture,
            $"{Options.YahooBaseUrl.TrimEnd('/')}/v8/finance/chart/{Uri.EscapeDataString(symbol)}" +
            $"?period1={from.ToUnixTimeSeconds()}&period2={to.ToUnixTimeSeconds()}&interval=1d&events=div%2Csplit");

        var call = await HttpClient.GetAsync(Profile, uri, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return CreateResponse(call, DataCategory.MarketData, ProviderPayloadFormat.Json, ProviderDatasets.YahooDailyBars, symbol);
    }

    /// <inheritdoc />
    public async Task<ProviderResponse> GetOptionChainAsync(
        OptionChainRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!request.Security.IsValid)
        {
            throw new ArgumentException("A security symbol is required to request an option chain.", nameof(request));
        }

        var symbol = request.Security.Symbol.Trim().ToUpperInvariant();
        var uri = string.Create(
            CultureInfo.InvariantCulture,
            $"{Options.YahooBaseUrl.TrimEnd('/')}/v7/finance/options/{Uri.EscapeDataString(symbol)}");

        if (request.Expiration is { } expiration)
        {
            var instant = new DateTimeOffset(expiration.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            uri = string.Create(CultureInfo.InvariantCulture, $"{uri}?date={instant.ToUnixTimeSeconds()}");
        }

        var call = await HttpClient.GetAsync(Profile, uri, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return CreateResponse(call, DataCategory.MarketData, ProviderPayloadFormat.Json, ProviderDatasets.YahooOptionChain, symbol);
    }

    private const string ConsentUri = "https://fc.yahoo.com";

    private readonly SemaphoreSlim _crumbLock = new(1, 1);
    private string? _crumb;

    private string CrumbUri => $"{Options.YahooBaseUrl.TrimEnd('/')}/v1/test/getcrumb";

    /// <inheritdoc />
    public async Task<ProviderResponse> GetMarketStatisticsAsync(
        SecurityLookup lookup,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lookup);

        if (!lookup.IsValid)
        {
            throw new ArgumentException("A security symbol is required to request a quote.", nameof(lookup));
        }

        var symbol = lookup.Symbol.Trim().ToUpperInvariant();
        var crumb = await EnsureCrumbAsync(cancellationToken).ConfigureAwait(false);
        var call = await GetQuoteAsync(symbol, crumb, cancellationToken).ConfigureAwait(false);

        return CreateResponse(call, DataCategory.MarketData, ProviderPayloadFormat.Json, ProviderDatasets.YahooQuote, symbol);
    }

    /// <summary>
    /// Requests one quote, carrying the crumb Yahoo now requires (<c>WI-0208</c>). The pair is bound to a cookie, so a refusal
    /// — Yahoo rotates the pair — drops it and asks once more rather than failing the refresh.
    /// </summary>
    /// <param name="symbol">Normalised ticker.</param>
    /// <param name="crumb">Crumb from <see cref="EnsureCrumbAsync"/>, when one could be obtained.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The call result.</returns>
    private async Task<ProviderCallResult> GetQuoteAsync(
        string symbol,
        string? crumb,
        CancellationToken cancellationToken)
    {
        var uri = QuoteUri(symbol, crumb);

        try
        {
            return await HttpClient.GetAsync(Profile, uri, cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (ProviderTransportException exception) when (exception.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            _crumb = null;

            var refreshed = await EnsureCrumbAsync(cancellationToken).ConfigureAwait(false);

            return await HttpClient
                .GetAsync(Profile, QuoteUri(symbol, refreshed), cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private string QuoteUri(string symbol, string? crumb)
    {
        var uri = string.Create(
            CultureInfo.InvariantCulture,
            $"{Options.YahooBaseUrl.TrimEnd('/')}/v7/finance/quote?symbols={Uri.EscapeDataString(symbol)}");

        return string.IsNullOrWhiteSpace(crumb)
            ? uri
            : string.Create(CultureInfo.InvariantCulture, $"{uri}&crumb={Uri.EscapeDataString(crumb)}");
    }

    /// <summary>
    /// Obtains Yahoo's crumb once, with the cookie it is bound to (<c>WI-0208</c>): the consent host sets the cookie even
    /// though it answers 404, and <c>/v1/test/getcrumb</c> then names the token the quote endpoint demands. A host that cannot
    /// supply one still gets an uncrumbed attempt, which the endpoint documents as anonymous.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The crumb, or <c>null</c> when none could be obtained.</returns>
    private async Task<string?> EnsureCrumbAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_crumb))
        {
            return _crumb;
        }

        await _crumbLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (!string.IsNullOrWhiteSpace(_crumb))
            {
                return _crumb;
            }

            try
            {
                await HttpClient
                    .GetAsync(Profile, ConsentUri, cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (ProviderTransportException)
            {
                // The consent host answers 404 and the transport raises on a non-success; the cookie it set is the point.
            }

            var call = await HttpClient
                .GetAsync(Profile, CrumbUri, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            var value = call.Content.Trim();

            // A crumb is a short token; an HTML page means the endpoint refused, and an empty attempt is better than a lie.
            _crumb = value.Length is > 0 and <= 32 && !value.Contains("<", StringComparison.Ordinal) ? value : null;

            return _crumb;
        }
        finally
        {
            _crumbLock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<ProviderResponse> GetSecurityIdentityAsync(
        SecurityLookup lookup,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lookup);

        if (!lookup.IsValid)
        {
            throw new ArgumentException("A security symbol is required to resolve an identity.", nameof(lookup));
        }

        var symbol = lookup.Symbol.Trim().ToUpperInvariant();
        var uri = string.Create(
            CultureInfo.InvariantCulture,
            $"{Options.YahooBaseUrl.TrimEnd('/')}/v1/finance/search?q={Uri.EscapeDataString(symbol)}&quotesCount=1&newsCount=0");

        var call = await HttpClient.GetAsync(Profile, uri, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return CreateResponse(call, DataCategory.MarketData, ProviderPayloadFormat.Json, ProviderDatasets.YahooTickerProfile, symbol);
    }
}
