using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PIQ.Application.Analytics;
using PIQ.Application.MarketData;
using PIQ.Application.Financials;
using PIQ.Application.Memory;
using PIQ.Application.Opportunities;
using PIQ.Application.Panels;
using PIQ.Application.Scheduling;
using PIQ.Application.Search;
using PIQ.Application.Thesis;

namespace PIQ.Application;

/// <summary>
/// Composition root for the application layer: the read, financial, thesis, lifecycle, health and composite scoring
/// services (WAVE-1.3, WAVE-1.4). Every registration is scoped because each service shares the request's unit of
/// work over the system of record; none of them holds state across a request.
/// </summary>
public static class ApplicationServiceCollectionExtensions
{
    /// <summary>Registers the application services.</summary>
    /// <param name="services">Service collection to extend.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddPiqApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // The clock is a dependency of the lifecycle and health services; a host that already supplied one keeps
        // it, so a test can control the recorded instants without changing production wiring.
        services.TryAddSingleton(TimeProvider.System);

        services.TryAddScoped<IOpportunityQueryService, OpportunityQueryService>();
        services.TryAddScoped<IOpportunityOnboardingService, OpportunityOnboardingService>();
        services.TryAddScoped<IOpportunityLifecycleService, OpportunityLifecycleService>();
        services.TryAddScoped<IOpportunityRefreshService, OpportunityRefreshService>();
        services.TryAddScoped<IOpportunityFillService, OpportunityFillService>();
        services.TryAddScoped<IOpportunityFillScheduleService, OpportunityFillScheduleService>();

        // The tracked tickers are a read of the opportunity table, not a scheduler concern: the fill schedule needs them whether or not the
        // scheduler is enabled, so the reader is registered with the application services (WAVE-3.54, WI-0237).
        services.TryAddScoped<ITrackedTickerReader, TrackedTickerReader>();
        services.TryAddScoped<IBarBackfillService, BarBackfillService>();
        services.TryAddScoped<IFinancialPerformanceService, FinancialPerformanceService>();
        services.TryAddScoped<IThesisService, ThesisService>();
        services.TryAddScoped<IThesisLifecycleService, ThesisLifecycleService>();
        services.TryAddScoped<IThesisHealthService, ThesisHealthService>();
        services.TryAddScoped<IThesisReviewService, ThesisReviewService>();
        services.TryAddScoped<IOpportunityMetricsService, OpportunityMetricsService>();
        services.TryAddScoped<IExpectationGovernanceService, ExpectationGovernanceService>();
        services.TryAddScoped<IExpectationService, ExpectationService>();
        services.TryAddScoped<IEventMetadataQueryService, EventMetadataQueryService>();
        services.TryAddScoped<IPerformanceAttributionService, PerformanceAttributionService>();
        services.TryAddScoped<IEventImpactService, EventImpactService>();
        services.TryAddScoped<IMemoryService, MemoryService>();
        services.TryAddScoped<IForecastVarianceService, ForecastVarianceService>();
        services.TryAddScoped<IOpportunityBarService, OpportunityBarService>();
        services.TryAddScoped<IOptionChainService, OptionChainService>();
        services.TryAddScoped<IBacktestService, BacktestService>();
        services.TryAddScoped<ICorrelationService, CorrelationService>();
        services.TryAddScoped<ISectorConcentrationService, SectorConcentrationService>();
        services.TryAddScoped<IOptionExposureService, OptionExposureService>();
        services.TryAddScoped<IRiskModelService, RiskModelService>();
        services.TryAddScoped<IMoifCalibrationService, MoifCalibrationService>();
        services.TryAddScoped<IValuationInputService, ValuationInputService>();
        services.TryAddScoped<IValuationAssumptionService, ValuationAssumptionService>();
        services.TryAddScoped<IValuationMethodInputService, ValuationMethodInputService>();
        services.TryAddScoped<IValuationAssessmentService, ValuationAssessmentService>();
        services.TryAddScoped<IValuationExecutionPlanService, ValuationExecutionPlanService>();
        services.TryAddScoped<IBulkHistoryService, BulkHistoryService>();
        services.TryAddScoped<IIngestionHistoryService, IngestionHistoryService>();
        services.TryAddScoped<IScoringWeightService, ScoringWeightService>();
        services.TryAddScoped<IValuationPassService, ValuationPassService>();
        services.TryAddScoped<IValuationBoardService, ValuationBoardService>();
        services.TryAddScoped<IValuationWorkbookService, ValuationWorkbookService>();
        services.TryAddScoped<ICupAndHandleService>(provider =>
            new CupAndHandleService(provider.GetRequiredService<PIQ.Domain.Interfaces.IOpportunityBarRepository>()));
        services.TryAddScoped<ITickerGroupService, TickerGroupService>();
        services.TryAddScoped<IPanelRegistryService, PanelRegistryService>();

        return services;
    }
}


