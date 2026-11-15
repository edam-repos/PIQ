namespace PIQ.Domain.Models;

/// <summary>
/// Security classification and normalization for an opportunity (PIQ 05, Domain 1 - Security Identity).
/// Stocks are supported initially; the shape remains extensible to options, ETFs and bonds.
/// </summary>
public class SecurityIdentity
{
    /// <summary>Ticker or symbol of the security.</summary>
    public string Symbol { get; set; } = string.Empty;

    /// <summary>Registered company or issuer name.</summary>
    public string CompanyName { get; set; } = string.Empty;

    /// <summary>Primary exchange on which the security trades.</summary>
    public string Exchange { get; set; } = string.Empty;

    /// <summary>Asset class (Stock, Option, ETF, Bond, ...).</summary>
    public string AssetType { get; set; } = string.Empty;

    /// <summary>Top-level sector classification.</summary>
    public string Sector { get; set; } = string.Empty;

    /// <summary>Industry classification within the sector.</summary>
    public string Industry { get; set; } = string.Empty;

    /// <summary>Sub-industry classification within the industry.</summary>
    public string SubIndustry { get; set; } = string.Empty;

    /// <summary>Country of domicile.</summary>
    public string Country { get; set; } = string.Empty;

    /// <summary>Trading currency.</summary>
    public string Currency { get; set; } = string.Empty;

    /// <summary>Date the security first listed.</summary>
    public DateTime IPODate { get; set; }

    /// <summary>Whether the security is currently active and tradable.</summary>
    public bool IsActive { get; set; }
}
