namespace PIQ.Domain.Models;

/// <summary>
/// Root canonical entity representing a single investment opportunity (PIQ 05, Opportunity Item).
/// Every opportunity has one authoritative identity and complete historical information for
/// the lifecycle of the position, from IPO through current period and future projections.
/// </summary>
public class OpportunityItem
{
    /// <summary>Single authoritative identifier for the opportunity.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary>
    /// When the opportunity was archived — the platform's "removed" state (<c>WAVE-3.21</c>, <c>DEC-146</c>): <c>null</c>
    /// means tracked. An archived row leaves the list and its counts, is skipped by every scheduled ingestion job and
    /// keeps its recorded history; it is restored by clearing this and <see cref="ArchivedBy"/>. This is deliberately not
    /// <see cref="SecurityIdentity.IsActive"/>, which is the <em>market's</em> "currently active and tradable" value and is
    /// overwritten by the next provider fetch.
    /// </summary>
    public DateTimeOffset? ArchivedAt { get; set; }

    /// <summary>The principal that archived the opportunity, recorded with <see cref="ArchivedAt"/> (<c>DEC-146</c>).</summary>
    public string? ArchivedBy { get; set; }

    /// <summary>Longest principal name the archive columns accept; the writer truncates to it.</summary>
    public const int ArchivedByMaximumLength = 128;

    /// <summary>Security classification and normalization (Domain 1).</summary>
    public SecurityIdentity Identity { get; set; } = new();

    /// <summary>Business understanding, products, services and value creation (Domain 2).</summary>
    public CompanyProfile CompanyProfile { get; set; } = new();

    /// <summary>Industry context and event intelligence (Domain 3).</summary>
    public IndustryProfile IndustryProfile { get; set; } = new();

    /// <summary>Living investment thesis, assumptions, risks and catalysts (Domain 11).</summary>
    public InvestmentThesis Thesis { get; set; } = new();

    /// <summary>PIQ composite intelligence scores (Domain 17).</summary>
    public OpportunityMetrics Metrics { get; set; } = new();

    /// <summary>Historical financial statements from IPO to present (Domain 4).</summary>
    public ICollection<FinancialPeriod> FinancialHistory { get; set; } = new List<FinancialPeriod>();

    /// <summary>Consensus, estimates and forecasts with actual comparison (Domain 6).</summary>
    public ICollection<ConsensusPeriod> ConsensusHistory { get; set; } = new List<ConsensusPeriod>();

    /// <summary>Daily market data and long-term price history (Domain 8).</summary>
    public ICollection<TradeBar> MarketHistory { get; set; } = new List<TradeBar>();

    /// <summary>Corporate, industry and macro events mapped to the opportunity (Domain 12).</summary>
    public ICollection<CorporateEvent> Events { get; set; } = new List<CorporateEvent>();

    /// <summary>News intelligence with sentiment classification (Domain 13).</summary>
    public ICollection<NewsItem> News { get; set; } = new List<NewsItem>();

    /// <summary>Options intelligence: chains, Greeks and strategy evaluation (Domain 10).</summary>
    public ICollection<OptionContract> OptionContracts { get; set; } = new List<OptionContract>();

    /// <summary>Performance attribution across the lifecycle (Domain 15).</summary>
    public ICollection<PerformanceRecord> PerformanceHistory { get; set; } = new List<PerformanceRecord>();

    /// <summary>Expectation governance records separating facts from expectations (Domain 14).</summary>
    public ICollection<ExpectationRecord> Expectations { get; set; } = new List<ExpectationRecord>();

    /// <summary>Digital investment memory artifacts and agent knowledge (Domain 16).</summary>
    public ICollection<KnowledgeArtifact> KnowledgeBase { get; set; } = new List<KnowledgeArtifact>();
}
