namespace PIQ.Infrastructure.Connectors;

/// <summary>
/// Configuration for the free-tier provider connectors (<c>PIQ:Connectors</c>). Nothing here has a compiled
/// secret: keys arrive as <c>${NAME}</c> placeholders resolved from the environment (DEC-015, DEC-016), and
/// a connector whose key is missing is disabled explicitly rather than silently collecting nothing
/// (PIQ 07 §6).
/// </summary>
public sealed class ConnectorOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "PIQ:Connectors";

    /// <summary>Timeout applied to a single provider HTTP call.</summary>
    public int RequestTimeoutSeconds { get; init; } = 20;

    /// <summary>Retry budget for one logical call; <c>0</c> means one attempt.</summary>
    public int RetryAttempts { get; init; } = 1;

    /// <summary>User-Agent sent to every provider. SEC requires a compliant, identifying agent.</summary>
    public string UserAgent { get; init; } = "PIQ-Platform/1.0 (investment intelligence)";

    /// <summary>Yahoo Finance base address.</summary>
    public string YahooBaseUrl { get; init; } = "https://query1.finance.yahoo.com";

    /// <summary>Finnhub base address.</summary>
    public string FinnhubBaseUrl { get; init; } = "https://finnhub.io/api/v1";

    /// <summary>Finnhub API key; empty disables the Finnhub connectors.</summary>
    public string FinnhubApiKey { get; init; } = string.Empty;

    /// <summary>SEC EDGAR data base address.</summary>
    public string SecBaseUrl { get; init; } = "https://data.sec.gov";

    /// <summary>SEC EDGAR archive base address used for filing documents.</summary>
    public string SecArchiveBaseUrl { get; init; } = "https://www.sec.gov";

    /// <summary>SEC EDGAR contact string; SEC rejects requests without one.</summary>
    public string SecUserAgent { get; init; } = string.Empty;

    /// <summary>FRED base address.</summary>
    public string FredBaseUrl { get; init; } = "https://api.stlouisfed.org/fred";

    /// <summary>FRED API key; empty disables the FRED connector.</summary>
    public string FredApiKey { get; init; } = string.Empty;

    /// <summary>Macro series collected by the scheduled macro job, whichever macro provider serves them.</summary>
    public IReadOnlyList<string> MacroSeries { get; init; } =
    [
        "DFF",       // Federal funds effective rate
        "CPIAUCSL",  // Consumer price index, all urban consumers
        "GDPC1",     // Real gross domestic product
        "UNRATE",    // Unemployment rate
    ];

    /// <summary>RSS/Atom feeds collected by the scheduled news job.</summary>
    public IReadOnlyList<NewsFeedOptions> NewsFeeds { get; init; } = [];

    /// <summary>Per-feed news definition.</summary>
    public sealed class NewsFeedOptions
    {
        /// <summary>Feed name recorded in provenance.</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>Absolute feed URL.</summary>
        public string Url { get; init; } = string.Empty;
    }
}
