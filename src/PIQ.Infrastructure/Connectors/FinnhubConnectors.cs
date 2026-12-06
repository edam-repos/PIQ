using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.Infrastructure.Connectors;

/// <summary>
/// Finnhub market-data connector: real-time indicative quotes and company profiles on the free tier, whose
/// published ceiling is 60 requests per minute. The quota is declared on the profile and enforced by the
/// request gate before a call leaves the process, so the connector does not discover the limit as an HTTP
/// 429 (PIQ 07 §6, WI-0013).
/// </summary>
public sealed class FinnhubMarketDataConnector : ConnectorProviderBase, IMarketDataProvider
{
    /// <summary>Provider identifier recorded in provenance.</summary>
    public const string ProviderId = "finnhub";

    /// <inheritdoc />
    public override ProviderCapabilityProfile Profile { get; } = new()
    {
        ProviderId = ProviderId,
        DisplayName = "Finnhub",
        Categories = [DataCategory.MarketData],
        Mode = ProviderMode.Active,
        Capabilities = ProviderCapability.RealTime | ProviderCapability.Indicative | ProviderCapability.Backfill,
        Freshness = ProviderFreshness.Realtime,
        Feed = "quote-v1 + profile2",
        TermsVersion = "finnhub-free-tier-2026-11",
        Quota = new ProviderQuota(RequestsPerMinute: 60, RequestsPerDay: 0, RowsPerCall: 0),
        Entitlement = ProviderEntitlement.Free,
        Datasets = [ProviderDatasets.FinnhubQuote, ProviderDatasets.FinnhubProfile],
    };

    /// <summary>Creates the connector.</summary>
    /// <param name="options">Connector configuration.</param>
    /// <param name="httpClient">Provider transport.</param>
    /// <param name="timeProvider">Clock for retrieval instants.</param>
    public FinnhubMarketDataConnector(
        ConnectorOptions options,
        IProviderHttpClient httpClient,
        TimeProvider timeProvider)
        : base(options, httpClient, timeProvider)
    {
    }

    /// <inheritdoc />
    public override bool IsConfigured => !string.IsNullOrWhiteSpace(Options.FinnhubApiKey);

    /// <summary>
    /// Finnhub's free tier does not include end-of-day candles; the capability profile says so instead of
    /// failing mid-run. End-of-day bars come from the Yahoo connector (PIQ 07 §6).
    /// </summary>
    /// <param name="request">Requested series.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always: the capability is not entitled on this tier.</exception>
    public Task<ProviderResponse> GetDailyBarsAsync(
        TradeBarRequest request,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(
            "Finnhub's free tier does not include end-of-day candles. Resolve ProviderCapability.Adjusted " +
            "for DataCategory.MarketData against a provider that declares it (Yahoo), or license the tier.");

    /// <inheritdoc />
    public async Task<ProviderResponse> GetMarketStatisticsAsync(
        SecurityLookup lookup,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lookup);
        EnsureConfigured();

        if (!lookup.IsValid)
        {
            throw new ArgumentException("A security symbol is required to request a quote.", nameof(lookup));
        }

        var symbol = lookup.Symbol.Trim().ToUpperInvariant();
        var uri = string.Create(
            CultureInfo.InvariantCulture,
            $"{Options.FinnhubBaseUrl.TrimEnd('/')}/quote?symbol={Uri.EscapeDataString(symbol)}");

        var call = await HttpClient
            .GetAsync(Profile, uri, ApiKeyHeaders(), cancellationToken)
            .ConfigureAwait(false);

        return CreateResponse(call, DataCategory.MarketData, ProviderPayloadFormat.Json, ProviderDatasets.FinnhubQuote, symbol);
    }

    /// <inheritdoc />
    public async Task<ProviderResponse> GetSecurityIdentityAsync(
        SecurityLookup lookup,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lookup);
        EnsureConfigured();

        if (!lookup.IsValid)
        {
            throw new ArgumentException("A security symbol is required to resolve an identity.", nameof(lookup));
        }

        var symbol = lookup.Symbol.Trim().ToUpperInvariant();
        var uri = string.Create(
            CultureInfo.InvariantCulture,
            $"{Options.FinnhubBaseUrl.TrimEnd('/')}/stock/profile2?symbol={Uri.EscapeDataString(symbol)}");

        var call = await HttpClient
            .GetAsync(Profile, uri, ApiKeyHeaders(), cancellationToken)
            .ConfigureAwait(false);

        return CreateResponse(call, DataCategory.MarketData, ProviderPayloadFormat.Json, ProviderDatasets.FinnhubProfile, symbol);
    }

    private Dictionary<string, string> ApiKeyHeaders() =>
        new(StringComparer.OrdinalIgnoreCase) { ["X-Finnhub-Token"] = Options.FinnhubApiKey };

    private void EnsureConfigured()
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException(
                $"The Finnhub connector is not configured: 'PIQ:Connectors:FinnhubApiKey' is empty. Set " +
                "FINNHUB_API_KEY in .env (or disable the connector). No key has a compiled default (DEC-016).");
        }
    }
}

/// <summary>
/// Finnhub news connector: general market news and per-symbol company news. It is a separate connector from
/// <see cref="FinnhubMarketDataConnector"/> because news is passive and event-driven while quotes are active
/// polled data — one profile cannot honestly describe both (PIQ 07 §2–§3).
/// </summary>
public sealed class FinnhubNewsConnector : ConnectorProviderBase, INewsProvider, ICompanyNewsProvider
{
    /// <summary>Provider identifier recorded in provenance.</summary>
    public const string ProviderId = "finnhub";

    /// <inheritdoc />
    public override ProviderCapabilityProfile Profile { get; } = new()
    {
        ProviderId = ProviderId,
        DisplayName = "Finnhub news",
        Categories = [DataCategory.News],
        Mode = ProviderMode.Passive,
        Capabilities = ProviderCapability.EventDriven | ProviderCapability.Backfill,
        Freshness = ProviderFreshness.Realtime,
        Feed = "market-news + company-news",
        TermsVersion = "finnhub-free-tier-2026-11",
        Quota = new ProviderQuota(RequestsPerMinute: 60, RequestsPerDay: 0, RowsPerCall: 0),
        Entitlement = ProviderEntitlement.Free,
        Datasets = [ProviderDatasets.FinnhubMarketNews],
    };

    /// <summary>Creates the connector.</summary>
    /// <param name="options">Connector configuration.</param>
    /// <param name="httpClient">Provider transport.</param>
    /// <param name="timeProvider">Clock for retrieval instants.</param>
    public FinnhubNewsConnector(
        ConnectorOptions options,
        IProviderHttpClient httpClient,
        TimeProvider timeProvider)
        : base(options, httpClient, timeProvider)
    {
    }

    /// <inheritdoc />
    public override bool IsConfigured => !string.IsNullOrWhiteSpace(Options.FinnhubApiKey);

    /// <inheritdoc />
    public async Task<ProviderResponse> GetNewsAsync(
        NewsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!IsConfigured)
        {
            throw new InvalidOperationException(
                "The Finnhub news connector is not configured: 'PIQ:Connectors:FinnhubApiKey' is empty. Set " +
                "FINNHUB_API_KEY in .env (or disable the connector). No key has a compiled default (DEC-016).");
        }

        var symbol = request.Symbols?.FirstOrDefault(symbol => !string.IsNullOrWhiteSpace(symbol));
        string uri;

        if (!string.IsNullOrWhiteSpace(symbol))
        {
            var normalised = symbol.Trim().ToUpperInvariant();
            var to = DateOnly.FromDateTime(TimeProvider.GetUtcNow().UtcDateTime);
            var from = request.Since is { } since
                ? DateOnly.FromDateTime(since.UtcDateTime)
                : to.AddDays(-7);

            uri = string.Create(
                CultureInfo.InvariantCulture,
                $"{Options.FinnhubBaseUrl.TrimEnd('/')}/company-news?symbol={Uri.EscapeDataString(normalised)}" +
                $"&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        }
        else
        {
            uri = string.Create(
                CultureInfo.InvariantCulture,
                $"{Options.FinnhubBaseUrl.TrimEnd('/')}/news?category=general");
        }

        var call = await HttpClient
            .GetAsync(Profile, uri, ApiKeyHeaders(), cancellationToken)
            .ConfigureAwait(false);

        var payload = TrimToMaxItems(call.Content, request.MaxItems);
        var trimmed = call with { Content = payload };

        return CreateResponse(
            trimmed,
            DataCategory.News,
            ProviderPayloadFormat.Json,
            ProviderDatasets.FinnhubMarketNews,
            symbol?.Trim().ToUpperInvariant());
    }

    private Dictionary<string, string> ApiKeyHeaders() =>
        new(StringComparer.OrdinalIgnoreCase) { ["X-Finnhub-Token"] = Options.FinnhubApiKey };

    /// <summary>Caps the returned items at <paramref name="maxItems"/> without altering the remaining bytes.</summary>
    private static string TrimToMaxItems(string payload, int maxItems)
    {
        if (maxItems <= 0)
        {
            return payload;
        }

        try
        {
            if (JsonNode.Parse(payload) is not JsonArray array || array.Count <= maxItems)
            {
                return payload;
            }

            var trimmed = new JsonArray();

            foreach (var node in array)
            {
                if (trimmed.Count == maxItems)
                {
                    break;
                }

                trimmed.Add(node?.DeepClone());
            }

            return trimmed.ToJsonString();
        }
        catch (JsonException)
        {
            // An unparsable body is returned untouched so the reader reports the provider's problem, not a
            // transport artefact created here.
            return payload;
        }
    }
}
