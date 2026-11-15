namespace PIQ.Domain.Models;

/// <summary>
/// Business understanding, products, services and value creation for an opportunity
/// (PIQ 05, Domain 2 - Company Intelligence). Enables the Opportunity Understanding Framework.
/// </summary>
public class CompanyProfile
{
    /// <summary>Narrative description of the business.</summary>
    public string BusinessDescription { get; set; } = string.Empty;

    /// <summary>How the business creates and captures value.</summary>
    public string BusinessModel { get; set; } = string.Empty;

    /// <summary>Stated mission of the company.</summary>
    public string MissionStatement { get; set; } = string.Empty;

    /// <summary>Product lines offered by the company.</summary>
    public ICollection<ProductLine> Products { get; set; } = new List<ProductLine>();

    /// <summary>Service lines offered by the company.</summary>
    public ICollection<ServiceLine> Services { get; set; } = new List<ServiceLine>();

    /// <summary>Named competitors.</summary>
    public ICollection<string> Competitors { get; set; } = new List<string>();

    /// <summary>Revenue streams through which the company monetizes.</summary>
    public ICollection<string> RevenueStreams { get; set; } = new List<string>();

    /// <summary>Durable strategic advantages (moats).</summary>
    public ICollection<string> StrategicAdvantages { get; set; } = new List<string>();

    /// <summary>Strategic risks that could undermine the advantages.</summary>
    public ICollection<string> StrategicRisks { get; set; } = new List<string>();
}

/// <summary>
/// A product line within a company profile. PIQ 05 references this type as part of
/// <see cref="CompanyProfile.Products"/>; fields cover the product identity and revenue contribution.
/// </summary>
public class ProductLine
{
    /// <summary>Product or product family name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Description of the product and its market position.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Share of total company revenue attributed to the product line.</summary>
    public decimal RevenueSharePercent { get; set; }
}

/// <summary>
/// A service line within a company profile. PIQ 05 references this type as part of
/// <see cref="CompanyProfile.Services"/>; fields cover the service identity and revenue contribution.
/// </summary>
public class ServiceLine
{
    /// <summary>Service or service family name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Description of the service and its market position.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Share of total company revenue attributed to the service line.</summary>
    public decimal RevenueSharePercent { get; set; }
}
