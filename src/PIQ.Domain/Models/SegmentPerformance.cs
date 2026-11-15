namespace PIQ.Domain.Models;

/// <summary>
/// Segment and product breakdown of financial performance
/// (PIQ 05, Domain 5 - Segment Performance). Examples: Cloud, AI, Office Productivity, Gaming, Devices.
/// </summary>
public class SegmentPerformance
{
    /// <summary>Name of the reporting segment.</summary>
    public string SegmentName { get; set; } = string.Empty;

    /// <summary>Segment revenue for the measured period.</summary>
    public decimal Revenue { get; set; }

    /// <summary>Segment growth expressed as a percentage.</summary>
    public decimal GrowthPercent { get; set; }

    /// <summary>Primary drivers behind the segment result.</summary>
    public string KeyDrivers { get; set; } = string.Empty;

    /// <summary>Narrative explanation of the segment outcome.</summary>
    public string NarrativeSummary { get; set; } = string.Empty;
}
