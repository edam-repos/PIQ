using System.Globalization;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.Infrastructure.Connectors;

/// <summary>
/// FRED macroeconomic connector: interest rates, CPI, real GDP and unemployment from the St. Louis Fed.
/// The free key allows 1,200 requests per minute; one series is collected per call so every payload carries
/// exactly one provenance record (WI-0015, PIQ 07 §4).
/// </summary>
public sealed class FredConnector : ConnectorProviderBase, IMacroDataProvider
{
    /// <summary>Provider identifier recorded in provenance.</summary>
    public const string ProviderId = "fred";

    /// <inheritdoc />
    public override ProviderCapabilityProfile Profile { get; } = new()
    {
        ProviderId = ProviderId,
        DisplayName = "FRED (Federal Reserve Economic Data)",
        Categories = [DataCategory.Macroeconomic],
        Mode = ProviderMode.Passive,
        Capabilities = ProviderCapability.EventDriven | ProviderCapability.Backfill | ProviderCapability.Bulk,
        Freshness = ProviderFreshness.Weekly,
        Feed = "series-observations",
        TermsVersion = "fred-public-terms-2026-11",
        Quota = new ProviderQuota(RequestsPerMinute: 1200, RequestsPerDay: 0, RowsPerCall: 0),
        Entitlement = ProviderEntitlement.Free,
        Datasets = [ProviderDatasets.FredObservations],
    };

    /// <summary>Creates the connector.</summary>
    /// <param name="options">Connector configuration.</param>
    /// <param name="httpClient">Provider transport.</param>
    /// <param name="timeProvider">Clock for retrieval instants.</param>
    public FredConnector(
        ConnectorOptions options,
        IProviderHttpClient httpClient,
        TimeProvider timeProvider)
        : base(options, httpClient, timeProvider)
    {
    }

    /// <inheritdoc />
    public override bool IsConfigured => !string.IsNullOrWhiteSpace(Options.FredApiKey);

    /// <inheritdoc />
    public async Task<ProviderResponse> GetSeriesAsync(
        MacroSeriesRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!IsConfigured)
        {
            throw new InvalidOperationException(
                "The FRED connector is not configured: 'ApiKeys:Fred' is empty. Set FRED_API_KEY in .env (or " +
                "disable the connector). No key has a compiled default (DEC-016).");
        }

        var series = request.SeriesIds.FirstOrDefault(id => !string.IsNullOrWhiteSpace(id));
        if (series is null)
        {
            throw new ArgumentException("At least one FRED series identifier is required.", nameof(request));
        }

        if (request.SeriesIds.Count > 1)
        {
            throw new ArgumentException(
                "FRED returns one series per call; request each series separately so every payload keeps its " +
                "own provenance record.",
                nameof(request));
        }

        var seriesId = series.Trim().ToUpperInvariant();
        var uri = string.Create(
            CultureInfo.InvariantCulture,
            $"{Options.FredBaseUrl.TrimEnd('/')}/series/observations?series_id={Uri.EscapeDataString(seriesId)}" +
            $"&api_key={Uri.EscapeDataString(Options.FredApiKey)}&file_type=json" +
            $"&observation_start={request.From:yyyy-MM-dd}&observation_end={request.To:yyyy-MM-dd}");

        var call = await HttpClient.GetAsync(Profile, uri, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var response = CreateResponse(
            call,
            DataCategory.Macroeconomic,
            ProviderPayloadFormat.Json,
            ProviderDatasets.FredObservations,
            seriesId);

        // The API key travels in the query string (FRED offers no header) — it must never reach a durable
        // provenance row, so the recorded URI is redacted.
        return response with
        {
            Provenance = response.Provenance with { SourceUri = RedactApiKey(call.Uri) },
        };
    }

    private static string RedactApiKey(string uri)
    {
        var marker = uri.IndexOf("api_key=", StringComparison.OrdinalIgnoreCase);

        if (marker < 0)
        {
            return uri;
        }

        var end = uri.IndexOf('&', marker);

        return end < 0
            ? string.Concat(uri.AsSpan(0, marker), "api_key=***")
            : string.Concat(uri.AsSpan(0, marker), "api_key=***", uri.AsSpan(end));
    }
}
