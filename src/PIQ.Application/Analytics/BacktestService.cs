using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Analytics;

/// <summary>
/// The recorded backtest read (<c>WI-0130</c>): evaluates a rule set over the bars the platform recorded for one
/// opportunity and serves the result with the history it actually held.
/// </summary>
public interface IBacktestService
{
    /// <summary>Evaluates the rule set over one opportunity's recorded bars.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="ruleSet">The validated rule set to evaluate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded backtest, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<OpportunityBacktestModel?> GetAsync(
        Guid opportunityId,
        BacktestRuleSet ruleSet,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Evaluates a rule set over one opportunity's recorded bars and projects the result for the client
/// (<c>WI-0129</c>, <c>WI-0130</c>).
/// </summary>
/// <remarks>
/// The service reads the whole recorded history through <see cref="IOpportunityBarRepository.ReadAllAsync"/> and hands it
/// to the pure <see cref="BacktestEngine"/>; it derives no number of its own. A rule set the recorded window cannot
/// evaluate is a result with a note, not an error, and an unknown opportunity is <c>null</c> for the route to translate
/// into <c>404</c>.
/// </remarks>
public sealed class BacktestService : IBacktestService
{
    private readonly IOpportunityBarRepository _bars;

    /// <summary>Creates the service.</summary>
    /// <param name="bars">Recorded bar history reader.</param>
    public BacktestService(IOpportunityBarRepository bars)
    {
        ArgumentNullException.ThrowIfNull(bars);
        _bars = bars;
    }

    /// <inheritdoc />
    public async Task<OpportunityBacktestModel?> GetAsync(
        Guid opportunityId,
        BacktestRuleSet ruleSet,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ruleSet);

        var series = await _bars
            .ReadAllAsync(opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (series is null)
        {
            return null;
        }

        var result = BacktestEngine.Evaluate(series, ruleSet);

        return new OpportunityBacktestModel(
            result.OpportunityId,
            result.Symbol,
            new BacktestRuleSetModel(
                result.RuleSet.FastWindow,
                result.RuleSet.SlowWindow,
                result.RuleSet.Label,
                result.RuleSet.MinimumSessions),
            new BacktestCoverageModel(
                result.Coverage.FirstRecordedSession,
                result.Coverage.LastRecordedSession,
                result.Coverage.RecordedSessions,
                result.Coverage.SpanDays,
                result.Coverage.EvaluatedSessions),
            result.Trades.Select(Map).ToArray(),
            new BacktestStatisticsModel(
                result.Statistics.ClosedTrades,
                result.Statistics.OpenTrades,
                result.Statistics.WinningTrades,
                result.Statistics.LosingTrades,
                result.Statistics.FlatTrades,
                result.Statistics.WinRatePercent,
                result.Statistics.MeanReturnPercent,
                result.Statistics.MedianReturnPercent,
                result.Statistics.CompoundedReturnPercent,
                result.Statistics.MaxDrawdownPercent),
            result.Note,
            result.EvidenceFingerprint);
    }

    private static BacktestTradeModel Map(BacktestTrade trade) => new(
        trade.Sequence,
        trade.EntrySignalSession,
        trade.EntrySession,
        trade.EntryPrice,
        trade.ExitSignalSession,
        trade.ExitSession,
        trade.ExitPrice,
        trade.ReturnPercent,
        trade.IsOpen,
        trade.EvidenceFingerprint);
}
