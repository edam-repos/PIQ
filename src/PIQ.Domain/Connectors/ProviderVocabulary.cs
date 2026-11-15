namespace PIQ.Domain.Connectors;

/// <summary>
/// The kinds of evidence PIQ collects (PIQ 07 §3–§4). A category is a property of the data, not of the
/// vendor: several providers may serve one category, and one provider may serve several.
/// </summary>
public enum DataCategory
{
    /// <summary>Quotes, end-of-day bars and market statistics.</summary>
    MarketData = 0,

    /// <summary>Financial statement periods and segment breakdowns.</summary>
    FinancialStatements = 1,

    /// <summary>Regulatory filing index entries and documents.</summary>
    Filings = 2,

    /// <summary>News, press releases and market commentary.</summary>
    News = 3,

    /// <summary>Macroeconomic series such as rates, CPI, GDP and unemployment.</summary>
    Macroeconomic = 4,
}

/// <summary>
/// How a category is collected (PIQ 07 §2). The mode decides scheduling, entitlement cost and failure
/// semantics, so it is declared by the provider rather than assumed by the caller.
/// </summary>
public enum ProviderMode
{
    /// <summary>Scheduled polling within a declared quota.</summary>
    Active = 0,

    /// <summary>Event driven: a new artifact appears and is pulled at least once.</summary>
    Passive = 1,

    /// <summary>Requested by a human or agent for one opportunity; returns a handle, never a blocking call.</summary>
    OnDemand = 2,
}

/// <summary>
/// How current the data delivered by a provider is. Delayed or end-of-day data is a different capability
/// from consolidated real-time data, not a degraded copy of it (PIQ 07 §3).
/// </summary>
public enum ProviderFreshness
{
    /// <summary>Consolidated or indicative data delivered as it trades.</summary>
    Realtime = 0,

    /// <summary>Quotes delayed by roughly fifteen minutes.</summary>
    Delayed15Minutes = 1,

    /// <summary>One observation per completed session.</summary>
    EndOfDay = 2,

    /// <summary>Weekly or otherwise periodic observations.</summary>
    Weekly = 3,
}

/// <summary>
/// What a provider can actually deliver for a category. Consumers ask for a capability — "adjusted
/// end-of-day closes" or "consolidated real-time prints" — and the router satisfies it from whichever
/// provider declares it (PIQ 07 §3).
/// </summary>
[Flags]
public enum ProviderCapability
{
    /// <summary>No declared capability; a profile with this value is not usable by the router.</summary>
    None = 0,

    /// <summary>Delayed rather than real-time observations.</summary>
    Delayed = 1 << 0,

    /// <summary>Observations delivered as they happen.</summary>
    RealTime = 1 << 1,

    /// <summary>Consolidated across venues, rather than a single indicative venue feed.</summary>
    Consolidated = 1 << 2,

    /// <summary>Indicative (one venue's) rather than consolidated pricing.</summary>
    Indicative = 1 << 3,

    /// <summary>Split and dividend adjusted series.</summary>
    Adjusted = 1 << 4,

    /// <summary>Event-driven category (news, filings, corporate actions).</summary>
    EventDriven = 1 << 5,

    /// <summary>Bulk history can be requested in one call.</summary>
    Bulk = 1 << 6,

    /// <summary>A missed window can be backfilled from the provider.</summary>
    Backfill = 1 << 7,
}

/// <summary>
/// Commercial basis of the feed. A free-tier deployment lacks a licensed capability instead of failing
/// mid-run (PIQ 07 §6).
/// </summary>
public enum ProviderEntitlement
{
    /// <summary>Free tier or public endpoint.</summary>
    Free = 0,

    /// <summary>Paid or licensed subscription.</summary>
    Licensed = 1,

    /// <summary>Internally produced data.</summary>
    Internal = 2,
}

/// <summary>
/// Declared quota for a provider. Zero means "not constrained by this dimension"; the router refuses to
/// exceed a positive limit rather than discovering it as an HTTP 429 (PIQ 07 §6).
/// </summary>
/// <param name="RequestsPerMinute">Permitted requests per minute; <c>0</c> when unbounded.</param>
/// <param name="RequestsPerDay">Permitted requests per day; <c>0</c> when unbounded.</param>
/// <param name="RowsPerCall">Maximum rows one call may return; <c>0</c> when unbounded.</param>
public sealed record ProviderQuota(int RequestsPerMinute, int RequestsPerDay, int RowsPerCall)
{
    /// <summary>A quota that constrains nothing.</summary>
    public static ProviderQuota Unlimited { get; } = new(0, 0, 0);

    /// <summary>True when either request dimension imposes a limit.</summary>
    public bool IsRateLimited => RequestsPerMinute > 0 || RequestsPerDay > 0;

    /// <summary>Returns whether a call returning <paramref name="rows"/> rows fits the declared limit.</summary>
    /// <param name="rows">Number of rows the call would return.</param>
    /// <returns><c>true</c> when the payload fits or the dimension is unbounded.</returns>
    public bool AllowsRows(int rows) => RowsPerCall <= 0 || rows <= RowsPerCall;
}
