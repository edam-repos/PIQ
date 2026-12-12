namespace PIQ.Domain.Opportunities;

/// <summary>
/// What the record already holds (<c>WAVE-3.52</c>, <c>WI-0235</c>): enough for a fill to tell a missing capture from a fresh one without
/// asking a provider.
/// </summary>
/// <param name="BarCount">Sessions recorded.</param>
/// <param name="NewestBarDate">Newest recorded session.</param>
/// <param name="StatementPeriods">Reported statement periods recorded.</param>
/// <param name="SegmentRows">Segment rows recorded.</param>
/// <param name="NewsRows">News rows recorded.</param>
/// <param name="FilingCount">Filing events recorded.</param>
/// <param name="NewestFilingRecordedAt">When the newest filing event was recorded.</param>
/// <param name="IneligibleReason">
/// Why the row cannot be filled at all — a fixture, or a symbol its providers say does not resolve — or <c>null</c> when it can
/// (<c>WAVE-3.55</c>, <c>WI-0238</c>).
/// </param>
public sealed record FillDataState(
    int BarCount,
    DateTime? NewestBarDate,
    int StatementPeriods,
    int SegmentRows,
    int NewsRows,
    int FilingCount,
    DateTimeOffset? NewestFilingRecordedAt,
    string? IneligibleReason = null);

/// <summary>
/// Reads what a record already holds, so a fill can skip what it already has (<c>WAVE-3.52</c>, <c>WI-0235</c>). It reads the platform's own
/// stores and never a provider: a freshness check must cost nothing.
/// </summary>
public interface IFillStateReader
{
    /// <summary>Reads the record's state.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What the record holds.</returns>
    Task<FillDataState> ReadAsync(Guid opportunityId, CancellationToken cancellationToken = default);
}
