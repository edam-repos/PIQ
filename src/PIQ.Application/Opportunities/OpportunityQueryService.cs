using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Opportunities;

/// <summary>
/// Orchestration contract for reading canonical opportunities (WI-0019). It turns repository rows into the API's
/// read models, so the endpoint layer contains no query and the mapping is testable on its own.
/// </summary>
public interface IOpportunityQueryService
{
    /// <summary>Lists opportunities matching a filter, with the total the filter matched.</summary>
    /// <param name="filter">Composable filter and paging.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One page of summaries.</returns>
    Task<OpportunityPageModel> ListAsync(
        OpportunityQueryFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>Reads one opportunity's detail view.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The detail view, or <c>null</c> when the opportunity does not exist.</returns>
    Task<OpportunityDetailModel?> GetAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default,
        bool includeHidden = false);

    /// <summary>Reads one opportunity's detail view by ticker symbol.</summary>
    /// <param name="symbol">Ticker symbol.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The detail view, or <c>null</c> when no opportunity holds that symbol.</returns>
    Task<OpportunityDetailModel?> GetBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default,
        bool includeHidden = false);

    /// <summary>Counts the opportunities a filter matches without materialising them.</summary>
    /// <param name="filter">Composable filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of matching opportunities.</returns>
    Task<int> CountAsync(OpportunityQueryFilter filter, CancellationToken cancellationToken = default);
}

/// <summary>
/// Default <see cref="IOpportunityQueryService"/>: reads through the aggregate and financial repositories and
/// projects them onto the read models. Read-only by construction — every repository call is untracked.
/// </summary>
public sealed class OpportunityQueryService : IOpportunityQueryService
{
    private const int RecentPeriodCount = 8;

    private readonly IOpportunityRepository _opportunities;
    private readonly IFinancialPerformanceRepository _financials;

    /// <summary>Creates the service.</summary>
    /// <param name="opportunities">Canonical opportunity reads.</param>
    /// <param name="financials">Reported financial history reads.</param>
    public OpportunityQueryService(
        IOpportunityRepository opportunities,
        IFinancialPerformanceRepository financials)
    {
        ArgumentNullException.ThrowIfNull(opportunities);
        ArgumentNullException.ThrowIfNull(financials);

        _opportunities = opportunities;
        _financials = financials;
    }

    /// <inheritdoc />
    public async Task<OpportunityPageModel> ListAsync(
        OpportunityQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var normalized = filter.Normalized();
        var rows = await _opportunities.QueryAsync(normalized, cancellationToken).ConfigureAwait(false);
        var total = await _opportunities.CountAsync(normalized, cancellationToken).ConfigureAwait(false);

        var items = rows.Select(opportunity => ToSummary(opportunity)).ToArray();

        return new OpportunityPageModel(items, total, normalized.Skip, normalized.Take);
    }

    /// <inheritdoc />
    public async Task<OpportunityDetailModel?> GetAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default,
        bool includeHidden = false)
    {
        var opportunity = await _opportunities.FindByIdAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        // WAVE-4.13 (WI-0265): a row that is not a usable security is not served by identifier either, so hiding it from
        // the list does not leave it reachable by link. The gates ask for it explicitly.
        if (!includeHidden && !OpportunityVisibility.IsVisible(opportunity.Identity))
        {
            return null;
        }

        return await ToDetailAsync(opportunity, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<OpportunityDetailModel?> GetBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default,
        bool includeHidden = false)
    {
        var opportunity = await _opportunities.FindBySymbolAsync(symbol, cancellationToken).ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        if (!includeHidden && !OpportunityVisibility.IsVisible(opportunity.Identity))
        {
            return null;
        }

        return await ToDetailAsync(opportunity, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<int> CountAsync(OpportunityQueryFilter filter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        return _opportunities.CountAsync(filter, cancellationToken);
    }

    private async Task<OpportunityDetailModel> ToDetailAsync(
        OpportunityItem opportunity,
        CancellationToken cancellationToken)
    {
        var market = await _opportunities
            .GetMarketStatisticsAsync(opportunity.OpportunityId, cancellationToken)
            .ConfigureAwait(false);

        var periods = await _financials
            .GetPeriodsAsync(opportunity.OpportunityId, cancellationToken)
            .ConfigureAwait(false);

        var recent = periods
            .OrderByDescending(period => period.PeriodEndDate)
            .Take(RecentPeriodCount)
            .OrderBy(period => period.PeriodEndDate)
            .Select(FinancialPeriodModel.From)
            .ToArray();

        return new OpportunityDetailModel(
            ToSummary(opportunity),
            ToCompanyBrief(opportunity.CompanyProfile),
            ToIndustryBrief(opportunity.IndustryProfile),
            opportunity.Metrics,
            market,
            recent);
    }

    private static OpportunitySummaryModel ToSummary(OpportunityItem opportunity) =>
        new(
            opportunity.OpportunityId,
            opportunity.Identity.Symbol,
            opportunity.Identity.CompanyName,
            opportunity.Identity.Exchange,
            opportunity.Identity.Sector,
            opportunity.Identity.Industry,
            opportunity.Identity.IsActive,
            ToThesisSummary(opportunity.Thesis),
            opportunity.ArchivedAt,
            opportunity.ArchivedBy);

    private static ThesisSummaryModel ToThesisSummary(InvestmentThesis? thesis) =>
        thesis is null
            ? new ThesisSummaryModel(
                Guid.Empty,
                string.Empty,
                0m,
                0m,
                0m,
                ThesisLifecycleState.Created,
                false,
                0,
                0,
                0,
                null)
            : new ThesisSummaryModel(
                thesis.ThesisId,
                thesis.ThesisStatement,
                thesis.ConfidenceScore,
                thesis.PredictabilityScore,
                thesis.ThesisHealthScore,
                thesis.LifecycleState,
                thesis.RequiresHumanReview,
                thesis.Assumptions.Count,
                thesis.Risks.Count,
                thesis.Catalysts.Count,
                thesis.LastHealthAssessmentAt);

    private static CompanyBriefModel ToCompanyBrief(CompanyProfile profile) =>
        new(
            profile.BusinessDescription,
            profile.BusinessModel,
            profile.MissionStatement,
            profile.Products.Select(product => product.Name).ToArray(),
            profile.Services.Select(service => service.Name).ToArray(),
            profile.Competitors.ToArray());

    private static IndustryBriefModel ToIndustryBrief(IndustryProfile profile) =>
        new(
            profile.Sector,
            profile.Industry,
            profile.IndustrySummary,
            profile.Trends.Select(trend => trend.Name).ToArray(),
            profile.Risks.Count);
}
