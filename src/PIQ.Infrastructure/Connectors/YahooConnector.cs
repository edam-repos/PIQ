using System.Globalization;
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
public sealed class YahooConnector : ConnectorProviderBase, IMarketDataProvider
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
        Feed = "chart-v8 + quote-v7 + search-v1",
        TermsVersion = "yahoo-public-terms-2026-11",
        Quota = ProviderQuota.Unlimited,
        Entitlement = ProviderEntitlement.Free,
        Datasets =
        [
            ProviderDatasets.YahooDailyBars,
            ProviderDatasets.YahooQuote,
            ProviderDatasets.YahooTickerProfile,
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
        var uri = string.Create(
            CultureInfo.InvariantCulture,
            $"{Options.YahooBaseUrl.TrimEnd('/')}/v7/finance/quote?symbols={Uri.EscapeDataString(symbol)}");

        var call = await HttpClient.GetAsync(Profile, uri, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return CreateResponse(call, DataCategory.MarketData, ProviderPayloadFormat.Json, ProviderDatasets.YahooQuote, symbol);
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
