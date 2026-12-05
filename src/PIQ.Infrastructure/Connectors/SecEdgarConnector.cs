using System.Globalization;
using System.Text.Json;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.Infrastructure.Connectors;

/// <summary>
/// SEC EDGAR connector: XBRL company facts (statement periods), the filing's XBRL instance (segment
/// revenue) and the submissions index (10-K/10-Q/8-K notices). The SEC publishes a 10 requests/second
/// ceiling and requires an identifying <c>User-Agent</c> with contact details; both are declared on the
/// profile and enforced by the request gate (WI-0014, PIQ 07 §6).
/// </summary>
public sealed class SecEdgarConnector : ConnectorProviderBase, IFinancialDataProvider
{
    /// <summary>Provider identifier recorded in provenance.</summary>
    public const string ProviderId = "sec-edgar";

    private static readonly HashSet<string> StatementForms = new(StringComparer.Ordinal) { "10-K", "10-Q" };

    private readonly SemaphoreSlim _cikGate = new(1, 1);
    private Dictionary<string, int>? _ciksByTicker;

    /// <inheritdoc />
    public override ProviderCapabilityProfile Profile { get; } = new()
    {
        ProviderId = ProviderId,
        DisplayName = "SEC EDGAR",
        Categories = [DataCategory.FinancialStatements, DataCategory.Filings],
        Mode = ProviderMode.Passive,
        Capabilities = ProviderCapability.EventDriven | ProviderCapability.Backfill | ProviderCapability.Bulk,
        Freshness = ProviderFreshness.EndOfDay,
        Feed = "companyfacts + submissions + filing-index",
        TermsVersion = "sec-edgar-public-terms-2026-11",
        // 10 requests/second is the SEC's published ceiling; the gate works per minute.
        Quota = new ProviderQuota(RequestsPerMinute: 600, RequestsPerDay: 0, RowsPerCall: 0),
        Entitlement = ProviderEntitlement.Free,
        Datasets =
        [
            ProviderDatasets.SecCompanyFacts,
            ProviderDatasets.SecSegmentInstance,
            ProviderDatasets.SecFilingsIndex,
        ],
    };

    /// <summary>Creates the connector.</summary>
    /// <param name="options">Connector configuration.</param>
    /// <param name="httpClient">Provider transport.</param>
    /// <param name="timeProvider">Clock for retrieval instants.</param>
    public SecEdgarConnector(
        ConnectorOptions options,
        IProviderHttpClient httpClient,
        TimeProvider timeProvider)
        : base(options, httpClient, timeProvider)
    {
    }

    /// <inheritdoc />
    public override bool IsConfigured => !string.IsNullOrWhiteSpace(Options.SecUserAgent);

    /// <inheritdoc />
    public async Task<ProviderResponse> GetFinancialStatementsAsync(
        FinancialStatementRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureConfigured();

        var symbol = RequireSymbol(request.Security);
        var cik = await ResolveCikAsync(symbol, cancellationToken).ConfigureAwait(false);

        var call = await HttpClient
            .GetAsync(Profile, CompanyFactsUri(cik), SecHeaders(), cancellationToken)
            .ConfigureAwait(false);

        return CreateResponse(
            call,
            DataCategory.FinancialStatements,
            ProviderPayloadFormat.Json,
            ProviderDatasets.SecCompanyFacts,
            symbol);
    }

    /// <inheritdoc />
    public async Task<ProviderResponse> GetSegmentPerformanceAsync(
        FinancialStatementRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureConfigured();

        var symbol = RequireSymbol(request.Security);
        var cik = await ResolveCikAsync(symbol, cancellationToken).ConfigureAwait(false);
        var accession = await FindLatestStatementAccessionAsync(cik, cancellationToken).ConfigureAwait(false);

        if (accession is null)
        {
            throw new InvalidOperationException(
                $"SEC EDGAR carries no 10-K or 10-Q filing for '{symbol}' (CIK {cik:D10}); there is no segment " +
                "instance document to read.");
        }

        var instanceName = await FindInstanceDocumentAsync(cik, accession, cancellationToken).ConfigureAwait(false);

        if (instanceName is null)
        {
            throw new InvalidOperationException(
                $"The SEC filing index for '{symbol}' accession {accession} lists no XBRL instance document.");
        }

        var uri = string.Create(
            CultureInfo.InvariantCulture,
            $"{Options.SecArchiveBaseUrl.TrimEnd('/')}/Archives/edgar/data/{cik}/{AccessionDirectory(accession)}/{instanceName}");

        var call = await HttpClient.GetAsync(Profile, uri, SecHeaders(), cancellationToken).ConfigureAwait(false);

        return CreateResponse(
            call,
            DataCategory.FinancialStatements,
            ProviderPayloadFormat.Xbrl,
            ProviderDatasets.SecSegmentInstance,
            symbol);
    }

    /// <inheritdoc />
    public async Task<ProviderResponse> GetCorporateActionsAsync(
        CorporateActionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureConfigured();

        var symbol = RequireSymbol(request.Security);
        var cik = await ResolveCikAsync(symbol, cancellationToken).ConfigureAwait(false);

        var call = await HttpClient
            .GetAsync(Profile, SubmissionsUri(cik), SecHeaders(), cancellationToken)
            .ConfigureAwait(false);

        return CreateResponse(
            call,
            DataCategory.Filings,
            ProviderPayloadFormat.Json,
            ProviderDatasets.SecFilingsIndex,
            symbol);
    }

    private string CompanyFactsUri(int cik) => string.Create(
        CultureInfo.InvariantCulture,
        $"{Options.SecBaseUrl.TrimEnd('/')}/api/xbrl/companyfacts/CIK{cik:D10}.json");

    private string SubmissionsUri(int cik) => string.Create(
        CultureInfo.InvariantCulture,
        $"{Options.SecBaseUrl.TrimEnd('/')}/submissions/CIK{cik:D10}.json");

    private static string AccessionDirectory(string accession) =>
        accession.Replace("-", string.Empty, StringComparison.Ordinal);

    private Dictionary<string, string> SecHeaders()
    {
        var agent = string.IsNullOrWhiteSpace(Options.SecUserAgent)
            ? Options.UserAgent
            : Options.SecUserAgent;

        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["User-Agent"] = agent,
            ["Accept-Encoding"] = "gzip, deflate",
        };
    }

    private static string RequireSymbol(SecurityLookup lookup)
    {
        ArgumentNullException.ThrowIfNull(lookup);

        if (!lookup.IsValid)
        {
            throw new ArgumentException("A security symbol is required to query SEC EDGAR.", nameof(lookup));
        }

        return lookup.Symbol.Trim().ToUpperInvariant();
    }

    private void EnsureConfigured()
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException(
                "The SEC EDGAR connector is not configured: 'PIQ:Connectors:Sec:UserAgent' is empty. Set " +
                "SEC_USER_AGENT in .env to a string that identifies you and a contact address; the SEC " +
                "rejects anonymous automation (DEC-016).");
        }
    }

    /// <summary>
    /// Resolves a ticker to a CIK through the SEC's published ticker map. The map changes rarely, so it is
    /// fetched once per connector instance and reused.
    /// </summary>
    private async Task<int> ResolveCikAsync(string symbol, CancellationToken cancellationToken)
    {
        if (_ciksByTicker is not null && _ciksByTicker.TryGetValue(symbol, out var cached))
        {
            return cached;
        }

        await _cikGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (_ciksByTicker is null)
            {
                var uri = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{Options.SecArchiveBaseUrl.TrimEnd('/')}/files/company_tickers.json");

                var call = await HttpClient.GetAsync(Profile, uri, SecHeaders(), cancellationToken)
                    .ConfigureAwait(false);

                _ciksByTicker = ParseTickerMap(call.Content);
            }
        }
        finally
        {
            _cikGate.Release();
        }

        if (_ciksByTicker.TryGetValue(symbol, out var cik))
        {
            return cik;
        }

        throw new InvalidOperationException(
            $"SEC EDGAR does not list ticker '{symbol}' in its company ticker map " +
            $"('{Options.SecArchiveBaseUrl.TrimEnd('/')}/files/company_tickers.json').");
    }

    private static Dictionary<string, int> ParseTickerMap(string payload)
    {
        using var document = JsonDocument.Parse(payload);
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in document.RootElement.EnumerateObject())
        {
            var ticker = entry.Value.GetStringOrNull("ticker");
            var cik = entry.Value.GetDecimalOrNull("cik_str");

            if (ticker is not null && cik is { } value)
            {
                map[ticker] = (int)value;
            }
        }

        return map;
    }

    private async Task<string?> FindLatestStatementAccessionAsync(int cik, CancellationToken cancellationToken)
    {
        var call = await HttpClient
            .GetAsync(Profile, SubmissionsUri(cik), SecHeaders(), cancellationToken)
            .ConfigureAwait(false);

        using var document = JsonDocument.Parse(call.Content);
        var recent = ProviderPayload.PropertyOrNull(
            ProviderPayload.PropertyOrNull(document.RootElement, "filings") ?? document.RootElement,
            "recent");

        if (recent is not { ValueKind: JsonValueKind.Object } filings)
        {
            return null;
        }

        var forms = ProviderPayload.PropertyOrNull(filings, "form");
        var accessions = ProviderPayload.PropertyOrNull(filings, "accessionNumber");
        var filingDates = ProviderPayload.PropertyOrNull(filings, "filingDate");

        if (forms is not { ValueKind: JsonValueKind.Array } formArray ||
            accessions is not { ValueKind: JsonValueKind.Array } accessionArray ||
            filingDates is not { ValueKind: JsonValueKind.Array } dateArray)
        {
            return null;
        }

        var count = Math.Min(formArray.GetArrayLength(), Math.Min(accessionArray.GetArrayLength(), dateArray.GetArrayLength()));
        var bestDate = DateOnly.MinValue;
        string? bestAccession = null;

        for (var index = 0; index < count; index++)
        {
            var form = formArray[index].GetString();
            var accession = accessionArray[index].GetString();
            var filed = ProviderValues.ParseDate(dateArray[index].GetString());

            if (form is null || accession is null || filed is null || !StatementForms.Contains(form))
            {
                continue;
            }

            if (filed.Value >= bestDate)
            {
                bestDate = filed.Value;
                bestAccession = accession;
            }
        }

        return bestAccession;
    }

    private async Task<string?> FindInstanceDocumentAsync(
        int cik,
        string accession,
        CancellationToken cancellationToken)
    {
        var uri = string.Create(
            CultureInfo.InvariantCulture,
            $"{Options.SecArchiveBaseUrl.TrimEnd('/')}/Archives/edgar/data/{cik}/{AccessionDirectory(accession)}/index.json");

        var call = await HttpClient.GetAsync(Profile, uri, SecHeaders(), cancellationToken).ConfigureAwait(false);

        using var document = JsonDocument.Parse(call.Content);
        var directory = ProviderPayload.PropertyOrNull(document.RootElement, "directory");
        var items = directory is { } directoryElement
            ? ProviderPayload.PropertyOrNull(directoryElement, "item")
            : null;

        if (items is not { ValueKind: JsonValueKind.Array } files)
        {
            return null;
        }

        // A modern filing names its XBRL instance '<ticker>-<date>_htm.xml', and the index also lists the viewer's
        // 'FilingSummary.xml' — which is XML, has no linkbase suffix, and carries no facts at all. Preferring the instance is
        // what makes the segment read possible; the earlier rule skipped it and read the summary (WI-0211).
        foreach (var file in files.EnumerateArray())
        {
            var name = file.GetStringOrNull("name");

            if (name is not null && name.EndsWith("_htm.xml", StringComparison.OrdinalIgnoreCase))
            {
                return name;
            }
        }

        foreach (var file in files.EnumerateArray())
        {
            var name = file.GetStringOrNull("name");

            if (name is null || !name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // The remaining XBRL files are linkbases or the viewer's summary; neither is an instance document.
            if (name.EndsWith("_cal.xml", StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith("_def.xml", StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith("_lab.xml", StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith("_pre.xml", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "FilingSummary.xml", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return name;
        }

        return null;
    }
}
