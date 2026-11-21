using System.Globalization;
using PIQ.Application.Memory;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Analytics;

/// <summary>The variance analysis of one opportunity, with the identity it was computed for (<c>WI-0034</c>).</summary>
/// <param name="OpportunityId">Opportunity analysed.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Analysis">The variance analysis.</param>
public sealed record ForecastVarianceResult(
    Guid OpportunityId,
    string Symbol,
    ForecastVarianceAnalysis Analysis);

/// <summary>What calibrating from a variance analysis produced (<c>WI-0034</c>).</summary>
/// <param name="IsRecorded">Whether a learning log was written.</param>
/// <param name="MemoryRecordId">Identifier of the recorded learning log, when one was written.</param>
/// <param name="Reason">Why nothing was recorded, when nothing was.</param>
/// <param name="Analysis">The analysis the calibration was derived from.</param>
public sealed record ForecastCalibrationResult(
    bool IsRecorded,
    Guid? MemoryRecordId,
    string Reason,
    ForecastVarianceAnalysis Analysis);

/// <summary>
/// Compares recorded expectations with recorded outcomes and turns the difference into a learning log
/// (<c>WI-0034</c>).
/// </summary>
public interface IForecastVarianceService
{
    /// <summary>Analyses the forecast accuracy of one opportunity. Records nothing.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The analysis, or <c>null</c> when the opportunity does not exist.</returns>
    Task<ForecastVarianceResult?> AnalyseAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Analyses and, when the analysis is assessable, records it in the Digital Investment Memory as a learning log.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="author">Principal recording the calibration.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The calibration outcome, or <c>null</c> when the opportunity does not exist.</returns>
    Task<ForecastCalibrationResult?> CalibrateAsync(
        Guid opportunityId,
        string author,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default <see cref="IForecastVarianceService"/>: the calculator decides, the memory stores the lesson.
/// </summary>
/// <remarks>
/// The calibration is a <em>new recorded fact</em>, never an edit of a past score: the learning log says what the forecast
/// accuracy was and what confidence it would support next time, and it is searchable through the memory afterwards
/// (<c>DEC-060</c>, <c>DEC-059</c>). Nothing here writes <c>OpportunityMetrics</c>, a thesis health score or an expectation
/// — the guardrail's rule applies to this service exactly as it applies to an agent.
/// </remarks>
public sealed class ForecastVarianceService : IForecastVarianceService
{
    private readonly IExpectationGovernanceRepository _expectations;
    private readonly IMemoryService _memory;

    /// <summary>Creates the service.</summary>
    /// <param name="expectations">Recorded expectations and the metrics stored beside them.</param>
    /// <param name="memory">Digital Investment Memory that receives the learning log.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public ForecastVarianceService(
        IExpectationGovernanceRepository expectations,
        IMemoryService memory)
    {
        ArgumentNullException.ThrowIfNull(expectations);
        ArgumentNullException.ThrowIfNull(memory);

        _expectations = expectations;
        _memory = memory;
    }

    /// <inheritdoc />
    public async Task<ForecastVarianceResult?> AnalyseAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await _expectations.ReadAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (snapshot is null)
        {
            return null;
        }

        var analysis = ForecastVarianceCalculator.Analyse(
            snapshot.Expectations.Select(recorded => recorded.Record),
            snapshot.ConfidenceScore);

        return new ForecastVarianceResult(snapshot.OpportunityId, snapshot.Symbol, analysis);
    }

    /// <inheritdoc />
    public async Task<ForecastCalibrationResult?> CalibrateAsync(
        Guid opportunityId,
        string author,
        CancellationToken cancellationToken = default)
    {
        var analysed = await AnalyseAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (analysed is null)
        {
            return null;
        }

        if (!analysed.Analysis.IsAssessable)
        {
            // Recording "we cannot tell yet" as a learning log would fill the memory with non-lessons.
            return new ForecastCalibrationResult(false, null, analysed.Analysis.Rationale, analysed.Analysis);
        }

        var draft = new MemoryRecordDraft(
            MemoryRecordKind.OutcomeNarrative,
            analysed.OpportunityId,
            analysed.Symbol,
            Title(analysed.Symbol, analysed.Analysis),
            Narrative(analysed.Symbol, analysed.Analysis),
            [analysed.Analysis.EvidenceFingerprint]);

        var validation = await _memory
            .RecordAsync(draft, author, cancellationToken)
            .ConfigureAwait(false);

        return new ForecastCalibrationResult(
            validation.IsValid,
            validation.Record?.MemoryRecordId,
            validation.Reason,
            analysed.Analysis);
    }

    private static string Title(string symbol, ForecastVarianceAnalysis analysis) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"Forecast variance for {symbol}: {analysis.RealisedAccuracyPercent!.Value.ToString("0.##", CultureInfo.InvariantCulture)}% of the numbers were right");

    private static string Narrative(string symbol, ForecastVarianceAnalysis analysis) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{analysis.Rationale} The confidence this record would support next time is {analysis.SuggestedConfidence!.Value.ToString("0.##", CultureInfo.InvariantCulture)}; applying it is a new recorded fact about the next expectation, not an edit of the confidence a past assessment carried ({symbol}, {analysis.ExpectedCount} recorded expectation(s)).");
}
