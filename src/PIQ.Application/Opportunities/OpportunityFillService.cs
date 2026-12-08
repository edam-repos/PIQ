namespace PIQ.Application.Opportunities;

/// <summary>One step of a record fill (<c>WAVE-3.51</c>, <c>WI-0233</c>).</summary>
/// <param name="Name">What the step filled, in the reader's words.</param>
/// <param name="Ran">Whether the step ran; a refused step is reported, not hidden.</param>
/// <param name="Rows">Rows the step wrote.</param>
/// <param name="Refused">Why the step or one of its sources could not be served.</param>
public sealed record FillStep(string Name, bool Ran, int Rows, IReadOnlyList<string> Refused);

/// <summary>What one fill of a tracked ticker's record did, step by step.</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the record belongs to.</param>
/// <param name="Steps">The steps, in the order they ran.</param>
/// <param name="RowsWritten">Rows written across every step.</param>
public sealed record OpportunityFillReport(
    Guid OpportunityId,
    string Symbol,
    IReadOnlyList<FillStep> Steps,
    int RowsWritten);

/// <summary>
/// Fills whatever a tracked ticker's record is missing (<c>WAVE-3.51</c>, <c>WI-0233</c>): the profile, snapshot, recent bars, reported
/// statements, segments and news; then years of history; then the filing index. It exists because a reader asking "why is this ticker
/// empty" should not have to know which of three actions fills which part — and because each step is still reported separately, so a
/// refusal names its own source.
/// </summary>
public interface IOpportunityFillService
{
    /// <summary>Fills one tracked ticker's record.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="actor">Principal the ingestion provenance names.</param>
    /// <param name="years">Span of history to backfill.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The step report, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<OpportunityFillReport?> FillAsync(
        Guid opportunityId,
        string actor,
        int years,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default fill: it delegates to the refresh, backfill and filing captures that already exist rather than writing anything itself, so the
/// single ingestion hand and the tier budget keep applying to every call.
/// </summary>
public sealed class OpportunityFillService(
    IOpportunityRefreshService refresh,
    IBarBackfillService backfill) : IOpportunityFillService
{
    /// <inheritdoc />
    public async Task<OpportunityFillReport?> FillAsync(
        Guid opportunityId,
        string actor,
        int years,
        CancellationToken cancellationToken = default)
    {
        var steps = new List<FillStep>();

        var refreshed = await refresh.RefreshAsync(opportunityId, actor, cancellationToken).ConfigureAwait(false);

        if (refreshed is null)
        {
            return null;
        }

        steps.Add(new FillStep(
            "profile, snapshot, recent bars, statements, segments and news",
            refreshed.ProfileRows + refreshed.StatisticsRows + refreshed.BarRows + refreshed.StatementRows + refreshed.SegmentRows + refreshed.NewsRows > 0,
            refreshed.ProfileRows + refreshed.StatisticsRows + refreshed.BarRows + refreshed.StatementRows + refreshed.SegmentRows + refreshed.NewsRows,
            refreshed.Refused));

        var bars = await backfill.BackfillAsync(opportunityId, years, actor, cancellationToken).ConfigureAwait(false);

        if (bars is not null)
        {
            steps.Add(new FillStep(
                $"{bars.Years} year(s) of daily history",
                bars.RowsWritten > 0,
                bars.RowsWritten,
                bars.Refused));
        }

        var filings = await refresh.RefreshFilingsAsync(opportunityId, actor, cancellationToken).ConfigureAwait(false);

        if (filings is not null)
        {
            steps.Add(new FillStep("the filing index", filings.RowsWritten > 0, filings.RowsWritten, filings.Refused));
        }

        return new OpportunityFillReport(opportunityId, refreshed.Symbol, steps, steps.Sum(step => step.Rows));
    }
}
