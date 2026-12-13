using PIQ.Domain.Models;

namespace PIQ.Application.Opportunities;

/// <summary>
/// Read projection of a canonical opportunity for API consumers (WI-0019, DEC-025). The API layer sees these
/// records only: EF navigations never cross the boundary, so a schema change cannot leak into a response
/// contract and a response cannot lazily load a table.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Authoritative ticker symbol.</param>
/// <param name="CompanyName">Registered company name.</param>
/// <param name="Exchange">Listing exchange.</param>
/// <param name="Sector">Sector classification.</param>
/// <param name="Industry">Industry classification.</param>
/// <param name="IsActive">Whether the market reports the security as currently active and tradable — not whether the platform tracks it.</param>
/// <param name="Thesis">Summary of the opportunity's living thesis.</param>
/// <param name="ArchivedAt">When the opportunity was archived; <c>null</c> while it is tracked (<c>DEC-146</c>).</param>
/// <param name="ArchivedBy">The principal that archived it; <c>null</c> while it is tracked.</param>
public sealed record OpportunitySummaryModel(
    Guid OpportunityId,
    string Symbol,
    string CompanyName,
    string Exchange,
    string Sector,
    string Industry,
    bool IsActive,
    ThesisSummaryModel Thesis,
    DateTimeOffset? ArchivedAt = null,
    string? ArchivedBy = null)
{
    /// <summary>Whether the opportunity has been archived — the platform's "removed" state, which keeps the record.</summary>
    public bool IsArchived => ArchivedAt is not null;
}

/// <summary>Read projection of a living thesis, without its child collections.</summary>
/// <param name="ThesisId">Thesis identifier.</param>
/// <param name="ThesisStatement">Narrative investment rationale.</param>
/// <param name="ConfidenceScore">Depth of supporting evidence (0-100).</param>
/// <param name="PredictabilityScore">Stability of the operating environment (0-100).</param>
/// <param name="ThesisHealthScore">Whether the recorded assumptions are holding (0-100).</param>
/// <param name="LifecycleState">Current lifecycle state.</param>
/// <param name="RequiresHumanReview">Whether the last assessment demands a human decision.</param>
/// <param name="AssumptionCount">Assumptions recorded.</param>
/// <param name="RiskCount">Risk factors recorded.</param>
/// <param name="CatalystCount">Catalysts recorded.</param>
/// <param name="LastHealthAssessmentAt">Instant of the last health assessment, when one was recorded.</param>
public sealed record ThesisSummaryModel(
    Guid ThesisId,
    string ThesisStatement,
    decimal ConfidenceScore,
    decimal PredictabilityScore,
    decimal ThesisHealthScore,
    ThesisLifecycleState LifecycleState,
    bool RequiresHumanReview,
    int AssumptionCount,
    int RiskCount,
    int CatalystCount,
    DateTime? LastHealthAssessmentAt);

/// <summary>Read projection of the company's business understanding (PIQ 05, Domain 2).</summary>
/// <param name="BusinessDescription">What the company does.</param>
/// <param name="BusinessModel">How it earns money.</param>
/// <param name="MissionStatement">Stated mission, when recorded.</param>
/// <param name="Products">Product lines.</param>
/// <param name="Services">Service lines.</param>
/// <param name="Competitors">Named competitors.</param>
public sealed record CompanyBriefModel(
    string BusinessDescription,
    string BusinessModel,
    string MissionStatement,
    IReadOnlyList<string> Products,
    IReadOnlyList<string> Services,
    IReadOnlyList<string> Competitors);

/// <summary>Read projection of the industry context (PIQ 05, Domain 3).</summary>
/// <param name="Sector">Sector classification.</param>
/// <param name="Industry">Industry classification.</param>
/// <param name="IndustrySummary">Narrative industry context.</param>
/// <param name="Trends">Industry trends by name.</param>
/// <param name="IndustryRiskCount">Number of recorded industry risks.</param>
public sealed record IndustryBriefModel(
    string Sector,
    string Industry,
    string IndustrySummary,
    IReadOnlyList<string> Trends,
    int IndustryRiskCount);

/// <summary>Read projection of one reported financial period (PIQ 05, Domain 4).</summary>
/// <param name="PeriodEndDate">Last day of the reporting period.</param>
/// <param name="FiscalQuarter">Fiscal quarter label.</param>
/// <param name="FiscalYear">Fiscal year label.</param>
/// <param name="Revenue">Reported revenue.</param>
/// <param name="GrossProfit">Reported gross profit.</param>
/// <param name="GrossMarginPercent">Reported gross margin percentage.</param>
/// <param name="OperatingIncome">Reported operating income.</param>
/// <param name="NetIncome">Reported net income.</param>
/// <param name="EPS">Reported earnings per share.</param>
/// <param name="FreeCashFlow">Reported free cash flow.</param>
public sealed record FinancialPeriodModel(
    DateTime PeriodEndDate,
    string FiscalQuarter,
    string FiscalYear,
    decimal Revenue,
    decimal GrossProfit,
    decimal GrossMarginPercent,
    decimal OperatingIncome,
    decimal NetIncome,
    decimal EPS,
    decimal FreeCashFlow,
    decimal? TotalAssets = null,
    decimal? TotalLiabilities = null,
    decimal? TotalDebt = null,
    decimal? CashAndEquivalents = null,
    decimal? DepreciationAndAmortization = null,
    decimal? SharesOutstanding = null,
    decimal? DividendsPerShare = null)
{
    /// <summary>Projects a reported period onto the read model. One projection, so two services cannot disagree.</summary>
    /// <param name="period">Reported period from the system of record.</param>
    /// <returns>The read model.</returns>
    public static FinancialPeriodModel From(FinancialPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        return new FinancialPeriodModel(
            period.PeriodEndDate,
            period.FiscalQuarter,
            period.FiscalYear,
            period.Revenue,
            period.GrossProfit,
            period.GrossMarginPercent,
            period.OperatingIncome,
            period.NetIncome,
            period.EPS,
            period.FreeCashFlow,
            period.TotalAssets,
            period.TotalLiabilities,
            period.TotalDebt,
            period.CashAndEquivalents,
            period.DepreciationAndAmortization,
            period.SharesOutstanding,
            period.DividendsPerShare);
    }
}

/// <summary>The canonical opportunity detail view: identity, context, scores and the latest reported facts.</summary>
/// <param name="Summary">Identity and thesis summary.</param>
/// <param name="Company">Business understanding.</param>
/// <param name="Industry">Industry context.</param>
/// <param name="Metrics">PIQ composite intelligence scores.</param>
/// <param name="Market">Latest market snapshot, when one was collected.</param>
/// <param name="RecentFinancials">Most recent reported periods, oldest first.</param>
public sealed record OpportunityDetailModel(
    OpportunitySummaryModel Summary,
    CompanyBriefModel Company,
    IndustryBriefModel Industry,
    OpportunityMetrics Metrics,
    MarketStatistics? Market,
    IReadOnlyList<FinancialPeriodModel> RecentFinancials);

/// <summary>One page of opportunity summaries, with the total the filter matched.</summary>
/// <param name="Items">Summaries in symbol order.</param>
/// <param name="TotalCount">Total opportunities matching the filter, ignoring paging.</param>
/// <param name="Skip">Rows skipped.</param>
/// <param name="Take">Page size that was applied.</param>
public sealed record OpportunityPageModel(
    IReadOnlyList<OpportunitySummaryModel> Items,
    int TotalCount,
    int Skip,
    int Take);
