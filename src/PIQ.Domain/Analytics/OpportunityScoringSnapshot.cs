using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// Everything the composite calculation may read, loaded in one snapshot from the system of record. The repository
/// that builds it owns no arithmetic and the calculator that consumes it owns no query, which is what lets the scores
/// be recomputed from a test without a database (WI-0025).
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Market">Latest recorded market snapshot, when one exists.</param>
/// <param name="Bars">Recorded daily bars.</param>
/// <param name="Contracts">Recorded option contracts.</param>
/// <param name="Financials">Reported financial periods.</param>
/// <param name="Events">Recorded corporate events.</param>
/// <param name="News">Recorded news items.</param>
/// <param name="Performance">Recorded performance attributions.</param>
/// <param name="Expectations">Recorded expectations.</param>
/// <param name="Thesis">The living thesis with its assumptions, when one exists.</param>
/// <param name="KnowledgeArtifactCount">Number of knowledge artifacts attached to the opportunity.</param>
public sealed record OpportunityScoringSnapshot(
    Guid OpportunityId,
    string Symbol,
    MarketStatistics? Market,
    IReadOnlyList<TradeBar> Bars,
    IReadOnlyList<OptionContract> Contracts,
    IReadOnlyList<FinancialPeriod> Financials,
    IReadOnlyList<CorporateEvent> Events,
    IReadOnlyList<NewsItem> News,
    IReadOnlyList<PerformanceRecord> Performance,
    IReadOnlyList<ExpectationRecord> Expectations,
    InvestmentThesis? Thesis,
    int KnowledgeArtifactCount)
{
    /// <summary>Stamps the snapshot with the calculation instant the scores are measured at.</summary>
    /// <param name="asOf">Calculation instant (UTC).</param>
    /// <returns>The context the seven dimensions read.</returns>
    public MoifScoringContext ToContext(DateTime asOf) => new()
    {
        AsOf = asOf,
        Market = Market,
        Bars = Bars,
        Contracts = Contracts,
        Financials = Financials,
        Events = Events,
        News = News,
        Performance = Performance,
        Expectations = Expectations,
        Thesis = Thesis,
        KnowledgeArtifactCount = KnowledgeArtifactCount,
    };
}
