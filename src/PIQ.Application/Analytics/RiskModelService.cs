using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Analytics;

/// <summary>
/// The recorded statistical reads of <c>WAVE-3.1</c>: the risk model fitted over recorded windows (<c>WI-0140</c> …
/// <c>WI-0142</c>) and the recorded analogue search of one opportunity (<c>WI-0143</c>).
/// </summary>
public interface IRiskModelService
{
    /// <summary>Fits the model over a cohort's recorded history and reports its hold-out error and estimates.</summary>
    /// <param name="opportunityIds">Canonical opportunity identifiers the cohort names; already validated.</param>
    /// <param name="windowSessions">Sessions each feature window spans.</param>
    /// <param name="horizonSessions">Sessions each forward window spans.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The read, with any identifier that resolved to nothing reported beside it.</returns>
    Task<RiskModelModel> GetAsync(
        IReadOnlyList<Guid> opportunityIds,
        int windowSessions,
        int horizonSessions,
        CancellationToken cancellationToken = default);

    /// <summary>Searches one opportunity's record for windows resembling its most recent one.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="windowSessions">Sessions each window spans.</param>
    /// <param name="horizonSessions">Sessions each recorded outcome spans.</param>
    /// <param name="neighbours">How many neighbours to report.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The analogue search, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<AnalogueModel?> GetAnaloguesAsync(
        Guid opportunityId,
        int windowSessions,
        int horizonSessions,
        int neighbours,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Resolves a cohort, builds the rows its recorded sessions support and hands them to the pure calculators
/// (<c>WI-0140</c> … <c>WI-0143</c>).
/// </summary>
/// <remarks>
/// The service derives no number of its own: <see cref="ModelTrainingSetBuilder"/> measures the rows,
/// <see cref="RiskModelCalculator"/> fits and judges, <see cref="AnalogueDiscovery"/> compares windows. It reads the whole
/// recorded history through <see cref="IOpportunityBarRepository.ReadAllAsync"/>, so the bound the repository applies is
/// visible in the coverage rather than hidden behind a page size.
/// </remarks>
public sealed class RiskModelService : IRiskModelService
{
    private readonly IPortfolioRiskRepository _cohort;
    private readonly IOpportunityBarRepository _bars;

    /// <summary>Creates the service.</summary>
    /// <param name="cohort">Recorded cohort identity reader.</param>
    /// <param name="bars">Recorded bar history reader.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public RiskModelService(IPortfolioRiskRepository cohort, IOpportunityBarRepository bars)
    {
        ArgumentNullException.ThrowIfNull(cohort);
        ArgumentNullException.ThrowIfNull(bars);

        _cohort = cohort;
        _bars = bars;
    }

    /// <inheritdoc />
    public async Task<RiskModelModel> GetAsync(
        IReadOnlyList<Guid> opportunityIds,
        int windowSessions,
        int horizonSessions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(opportunityIds);

        var members = await _cohort
            .ReadCohortAsync(opportunityIds, cancellationToken)
            .ConfigureAwait(false);

        var resolved = members.Select(member => member.OpportunityId).ToHashSet();
        var missing = opportunityIds.Where(id => !resolved.Contains(id)).ToArray();

        var series = new List<RecordedBarSeries>(members.Count);

        foreach (var member in members)
        {
            var recorded = await _bars
                .ReadAllAsync(member.OpportunityId, cancellationToken)
                .ConfigureAwait(false);

            if (recorded is not null)
            {
                series.Add(recorded);
            }
        }

        var set = ModelTrainingSetBuilder.Build(series, windowSessions, horizonSessions);
        var evaluation = RiskModelCalculator.Evaluate(set);

        var estimates = new List<RiskModelEstimateModel>();

        if (evaluation is { IsAssessable: true, Fit: { } fit })
        {
            foreach (var member in series)
            {
                var window = ModelTrainingSetBuilder.Project(member, windowSessions);
                if (window is null)
                {
                    continue;
                }

                estimates.Add(new RiskModelEstimateModel(
                    window.OpportunityId,
                    window.Symbol,
                    window.WindowEnd,
                    window.WindowStart,
                    fit.Predict(window.Features),
                    evaluation.HoldOutMeanAbsoluteError,
                    window.Features[0],
                    window.Features[1],
                    window.Features[2]));
            }
        }

        var note = evaluation.IsAssessable
            ? string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"Each estimate is the model's prediction of annualised volatility over the {horizonSessions} session(s) after its window, made from the {windowSessions} recorded session(s) before. It is an estimate with the hold-out error stated beside it — not a forecast of price, a target or a recommendation.")
            : evaluation.Reason;

        var coefficients = evaluation.Fit is { } fitted
            ? fitted.Coefficients
                .Select((coefficient, index) => new RiskModelCoefficientModel(
                    RiskModelCalculator.FeatureNames[index],
                    coefficient,
                    fitted.FeatureMeans[index],
                    fitted.FeatureScales[index]))
                .ToArray()
            : [];

        return new RiskModelModel(
            evaluation.IsAssessable,
            evaluation.Reason,
            new RiskModelCoverageModel(
                set.Coverage.Members,
                set.Coverage.MembersWithWindows,
                set.Coverage.Observations,
                set.Coverage.FirstWindowStart,
                set.Coverage.LastWindowEnd,
                set.Coverage.WindowSessions,
                set.Coverage.HorizonSessions,
                set.Coverage.Absences),
            evaluation.Split is { } split
                ? new RiskModelSplitModel(
                    split.TrainingRows,
                    split.HoldOutRows,
                    split.EmbargoedRows,
                    split.HoldOutStartsOn,
                    split.TrainingEndsBy)
                : null,
            coefficients,
            evaluation.HoldOutMeanAbsoluteError,
            evaluation.HoldOutRootMeanSquaredError,
            evaluation.BaselineMeanAbsoluteError,
            evaluation.HoldOutBias,
            evaluation.Buckets
                .Select(bucket => new RiskModelBucketModel(
                    bucket.Band,
                    bucket.Rows,
                    bucket.MeanPredicted,
                    bucket.MeanRealised))
                .ToArray(),
            estimates,
            note,
            evaluation.EvidenceFingerprint,
            missing);
    }

    /// <inheritdoc />
    public async Task<AnalogueModel?> GetAnaloguesAsync(
        Guid opportunityId,
        int windowSessions,
        int horizonSessions,
        int neighbours,
        CancellationToken cancellationToken = default)
    {
        var series = await _bars
            .ReadAllAsync(opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (series is null)
        {
            return null;
        }

        var result = AnalogueDiscovery.Discover(series, windowSessions, horizonSessions, neighbours);

        return new AnalogueModel(
            result.IsAssessable,
            result.Reason,
            result.WindowStart,
            result.WindowEnd,
            result.WindowSessions,
            result.HorizonSessions,
            result.Candidates,
            result.Analogues
                .Select(analogue => new RecordedAnalogueModel(
                    analogue.WindowStart,
                    analogue.WindowEnd,
                    analogue.PathDistance,
                    analogue.OutcomeEnd,
                    analogue.ForwardReturnPercent,
                    analogue.ForwardVolatilityPercent))
                .ToArray(),
            result.MedianForwardReturnPercent,
            result.MeanForwardVolatilityPercent,
            result.Note,
            result.EvidenceFingerprint);
    }
}
