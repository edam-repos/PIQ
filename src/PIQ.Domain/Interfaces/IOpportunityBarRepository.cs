using PIQ.Domain.Analytics;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Reads the recorded daily bars of one opportunity (<c>WI-0099</c>, <c>WI-0130</c>). The client's quote and volume panel
/// and the recorded backtest are the consumers: they render or evaluate the sessions the ingestion path stored and never
/// reach the database themselves (<c>AGENTS.md</c> §2.3).
/// </summary>
/// <remarks>
/// The page limit on <see cref="ReadRecentAsync"/> is applied to the <em>most recent</em> sessions, because a chart of a
/// long history is read from its end. <see cref="ReadAllAsync"/> exists for an analysis that must see the whole recorded
/// window; it is bounded too, and says how much it left behind through <see cref="RecordedBarSeries.TotalRecordedBars"/>.
/// Both return the series oldest first so a caller draws or evaluates left-to-right without reversing it.
/// </remarks>
public interface IOpportunityBarRepository
{
    /// <summary>Reads the most recent recorded bars of one opportunity, oldest first.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum number of sessions to return, counted back from the latest.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The series, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<RecordedBarSeries?> ReadRecentAsync(
        Guid opportunityId,
        int take,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the recorded history of one opportunity, oldest first, up to the repository's bounded ceiling.
    /// </summary>
    /// <remarks>
    /// A recorded backtest must evaluate a window, not a page that stops at the caller's chart size, so this read returns
    /// everything the table holds up to the ceiling. When the table holds more, the most recent ceiling's worth is
    /// returned and <see cref="RecordedBarSeries.TotalRecordedBars"/> reports the full count, so the caller can say what
    /// it did not evaluate.
    /// </remarks>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The series, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<RecordedBarSeries?> ReadAllAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);
}
