using PIQ.Domain.Analytics;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Reads the recorded daily bars of one opportunity (<c>WI-0099</c>). The client's quote and volume panel is the
/// consumer: it renders the sessions the ingestion path stored and never reaches the database itself
/// (<c>AGENTS.md</c> §2.3).
/// </summary>
/// <remarks>
/// The page limit is applied to the <em>most recent</em> sessions, because a chart of a long history is read from its
/// end. The series is returned oldest first so a caller draws left-to-right without reversing it, and the total is
/// reported beside the page so "the last 40 of 400" cannot be confused with "40".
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
}
