namespace PIQ.Domain.Models;

/// <summary>
/// Industry context that is maintained independently of any single company
/// (PIQ 05, Domain 3 - Industry Intelligence).
/// </summary>
public class IndustryProfile
{
    /// <summary>Top-level sector classification.</summary>
    public string Sector { get; set; } = string.Empty;

    /// <summary>Industry classification within the sector.</summary>
    public string Industry { get; set; } = string.Empty;

    /// <summary>Narrative summary of the current industry state.</summary>
    public string IndustrySummary { get; set; } = string.Empty;

    /// <summary>Structural and cyclical trends affecting the industry.</summary>
    public ICollection<IndustryTrend> Trends { get; set; } = new List<IndustryTrend>();

    /// <summary>Industry-level risks.</summary>
    public ICollection<IndustryRisk> Risks { get; set; } = new List<IndustryRisk>();

    /// <summary>Industry and macroeconomic events that shape the outlook.</summary>
    public ICollection<IndustryEvent> IndustryEvents { get; set; } = new List<IndustryEvent>();
}

/// <summary>
/// A trend affecting an industry. PIQ 05 references this type as part of
/// <see cref="IndustryProfile.Trends"/> without prescribing its fields.
/// </summary>
public class IndustryTrend
{
    /// <summary>Short name of the trend.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Description of the trend and its drivers.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Direction of the trend (Improving, Stable, Deteriorating).</summary>
    public string Direction { get; set; } = string.Empty;

    /// <summary>Expected time horizon over which the trend plays out.</summary>
    public string TimeHorizon { get; set; } = string.Empty;
}

/// <summary>
/// An industry-level risk. PIQ 05 references this type as part of
/// <see cref="IndustryProfile.Risks"/> without prescribing its fields.
/// </summary>
public class IndustryRisk
{
    /// <summary>Short name of the risk.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Description of the risk and its transmission path.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Severity classification (Low, Moderate, High, Severe).</summary>
    public string Severity { get; set; } = string.Empty;

    /// <summary>Likelihood classification (Unlikely, Possible, Likely).</summary>
    public string Likelihood { get; set; } = string.Empty;
}

/// <summary>
/// An industry or macroeconomic event. Mirrors the event classification used for
/// <see cref="CorporateEvent"/> so event intelligence can treat industry and company events uniformly.
/// </summary>
public class IndustryEvent
{
    /// <summary>Date the event occurred or was published.</summary>
    public DateTime EventDate { get; set; }

    /// <summary>Event category (Regulatory, Macroeconomic, Competitive, Technology, ...).</summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>Headline of the event.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Narrative summary of the event.</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>Impact classification from Strong Positive through Strong Negative.</summary>
    public string ImpactClassification { get; set; } = string.Empty;
}
