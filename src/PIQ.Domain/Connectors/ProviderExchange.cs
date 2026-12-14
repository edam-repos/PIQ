namespace PIQ.Domain.Connectors;

/// <summary>
/// Physical form of a provider payload. The connector declares it so the normalizer can select the right
/// reader without guessing, and so the content catalog stores an honest media type.
/// </summary>
public enum ProviderPayloadFormat
{
    /// <summary>JSON document.</summary>
    Json = 0,

    /// <summary>XML document, including RSS and Atom feeds.</summary>
    Xml = 1,

    /// <summary>XBRL instance or taxonomy document.</summary>
    Xbrl = 2,

    /// <summary>Delimited text.</summary>
    Csv = 3,

    /// <summary>Plain text.</summary>
    Text = 4,
}

/// <summary>
/// One unfiltered payload as the provider returned it, plus the provenance that must follow it into
/// every canonical row. Connectors produce this and stop: they never map fields, because the normalizer
/// is the only component allowed to know a vendor's payload shape (PIQ 07 §5.1).
/// </summary>
public sealed record ProviderResponse
{
    /// <summary>Provider that produced the payload.</summary>
    public required string ProviderId { get; init; }

    /// <summary>Category of the payload.</summary>
    public required DataCategory Category { get; init; }

    /// <summary>Physical form of <see cref="Payload"/>.</summary>
    public required ProviderPayloadFormat Format { get; init; }

    /// <summary>Raw payload exactly as received, so nothing is fetched and then discarded.</summary>
    public required string Payload { get; init; }

    /// <summary>Where the payload came from and when.</summary>
    public required ProviderProvenance Provenance { get; init; }

    /// <summary>
    /// Subject of the payload: the security symbol when the category is security-scoped, otherwise the
    /// series or feed identifier (a FRED series id, an RSS feed name) so the payload stays attributable.
    /// </summary>
    public string? Symbol { get; init; }

    /// <summary>Dataset name within the provider, for example <c>eod-bars</c> or <c>market-news</c>.</summary>
    public required string Dataset { get; init; }

    /// <summary>Media type that matches <see cref="Format"/>, for catalog storage.</summary>
    public string ContentType => Format switch
    {
        ProviderPayloadFormat.Json => "application/json",
        ProviderPayloadFormat.Xml => "application/xml",
        ProviderPayloadFormat.Xbrl => "application/xbrl+xml",
        ProviderPayloadFormat.Csv => "text/csv",
        _ => "text/plain",
    };
}

/// <summary>Identifies the security a request is about.</summary>
/// <param name="Symbol">Ticker or symbol.</param>
/// <param name="Exchange">Optional exchange restriction, when a symbol is ambiguous.</param>
public sealed record SecurityLookup(string Symbol, string? Exchange = null)
{
    /// <summary>Returns whether a lookup is usable (a symbol is present).</summary>
    public bool IsValid => !string.IsNullOrWhiteSpace(Symbol);
}

/// <summary>Request for a daily price series.</summary>
/// <param name="Security">Security to retrieve.</param>
/// <param name="From">First trading date, inclusive.</param>
/// <param name="To">Last trading date, inclusive.</param>
/// <param name="Adjusted">Requests split and dividend adjusted closes where the provider supports them.</param>
public sealed record TradeBarRequest(SecurityLookup Security, DateOnly From, DateOnly To, bool Adjusted = true);

/// <summary>Request for a listed option chain (<c>WAVE-5.2</c>, <c>WI-0301</c>).</summary>
/// <param name="Security">Underlying security.</param>
/// <param name="Expiration">One expiry to request, or <c>null</c> for the nearest listed chain.</param>
public sealed record OptionChainRequest(SecurityLookup Security, DateOnly? Expiration = null);

/// <summary>Request for statement periods and their filing context.</summary>
/// <param name="Security">Security to retrieve.</param>
/// <param name="FormTypes">Filing forms to consider, for example <c>10-K</c> and <c>10-Q</c>; empty means the provider default.</param>
/// <param name="Since">Optional earliest period end date.</param>
public sealed record FinancialStatementRequest(
    SecurityLookup Security,
    IReadOnlyList<string>? FormTypes = null,
    DateOnly? Since = null);

/// <summary>Request for corporate action notices (dividends, splits, buybacks, 8-K events).</summary>
/// <param name="Security">Security to retrieve.</param>
/// <param name="From">Earliest event date, inclusive.</param>
/// <param name="To">Latest event date, inclusive.</param>
public sealed record CorporateActionRequest(SecurityLookup Security, DateOnly From, DateOnly To);

/// <summary>Request for a news stream.</summary>
/// <param name="Symbols">Symbols to restrict to; empty means the provider's general market feed.</param>
/// <param name="Since">Optional earliest publication instant.</param>
/// <param name="MaxItems">Maximum number of items to return.</param>
/// <param name="Feed">
/// Optional named feed, for aggregators that publish several. A feed name is a source identifier, not a
/// vendor: one aggregator may serve many feeds and they are collected separately so each payload keeps
/// its own provenance and raw artifact.
/// </param>
public sealed record NewsRequest(
    IReadOnlyList<string>? Symbols = null,
    DateTimeOffset? Since = null,
    int MaxItems = 50,
    string? Feed = null);

/// <summary>Request for one or more macroeconomic series.</summary>
/// <param name="SeriesIds">Provider series identifiers, for example <c>DFF</c> or <c>CPIAUCSL</c>.</param>
/// <param name="From">Earliest observation date, inclusive.</param>
/// <param name="To">Latest observation date, inclusive.</param>
public sealed record MacroSeriesRequest(IReadOnlyList<string> SeriesIds, DateOnly From, DateOnly To);
