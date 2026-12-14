namespace PIQ.Domain.Analytics;

/// <summary>
/// One peer's recorded multiples as the cohort read serves them (<c>WAVE-4.1</c>, PIQ 09 §3.2). A peer that cannot be
/// measured is listed with its own reason rather than dropped silently.
/// </summary>
/// <param name="Symbol">Ticker the peer is filed under.</param>
/// <param name="Sector">Recorded sector, the cohort's basis.</param>
/// <param name="Pe">Recorded-price ÷ trailing-twelve-month EPS, when both are recorded and positive.</param>
/// <param name="Ps">Recorded market value ÷ trailing-twelve-month revenue, when both are recorded and positive.</param>
/// <param name="Note">Why a multiple is absent for this peer, or <c>null</c> when all were computed.</param>
/// <param name="Ebitda">Enterprise value ÷ trailing-twelve-month EBITDA, when the record supports both (DEC-183).</param>
public sealed record PeerMultipleRow(string Symbol, string Sector, decimal? Pe, decimal? Ps, string? Note, decimal? Ebitda = null);

/// <summary>
/// The median of one peer multiple over a cohort (<c>WAVE-4.1</c>), with the evidence a median needs to be read: how many
/// peers it was taken over, how many were excluded, and the range it spans.
/// </summary>
/// <param name="Measure">The multiple's name (<c>P/E</c>, <c>P/S</c>).</param>
/// <param name="IsAssessable">Whether the cohort met the platform's minimum peer count.</param>
/// <param name="Median">The median, when assessable.</param>
/// <param name="Count">Peers the median was taken over.</param>
/// <param name="Excluded">Peers in the cohort that had no computable multiple.</param>
/// <param name="Minimum">Lowest peer multiple, when assessable.</param>
/// <param name="Maximum">Highest peer multiple, when assessable.</param>
/// <param name="Reason">Why the median is absent, or what it was taken over.</param>
public sealed record PeerMultipleMedian(
    string Measure,
    bool IsAssessable,
    decimal? Median,
    int Count,
    int Excluded,
    decimal? Minimum,
    decimal? Maximum,
    string Reason);

/// <summary>
/// The peer-median arithmetic PIQ 09 §3.2 needs (<c>WAVE-4.1</c>): a median over the cohort's assessable multiples, refused
/// below the platform's minimum so a two-peer "median" cannot be presented as a peer view.
/// </summary>
public static class PeerMultipleCalculator
{
    /// <summary>Assessable peers a median requires.</summary>
    public const int MinimumPeers = 3;

    /// <summary>Decimal places a served median carries.</summary>
    public const int MedianDecimalPlaces = 4;

    /// <summary>Computes one measure's median over the cohort.</summary>
    /// <param name="measure">The multiple's name.</param>
    /// <param name="values">One value per peer; <c>null</c> marks a peer with no computable multiple.</param>
    /// <returns>The median with its counts and range, or the reason it is absent.</returns>
    public static PeerMultipleMedian Median(string measure, IReadOnlyList<decimal?> values)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(measure);
        ArgumentNullException.ThrowIfNull(values);

        var included = values.Where(value => value is not null).Select(value => value!.Value).Order().ToArray();
        var excluded = values.Count - included.Length;

        if (included.Length < MinimumPeers)
        {
            return new PeerMultipleMedian(
                measure,
                false,
                null,
                included.Length,
                excluded,
                null,
                null,
                $"The cohort holds {included.Length} assessable peer(s) for {measure}; {MinimumPeers} are required for a median, and {excluded} excluded for a missing fact.");
        }

        var middle = included.Length / 2;
        var median = included.Length % 2 == 1
            ? included[middle]
            : (included[middle - 1] + included[middle]) / 2m;

        return new PeerMultipleMedian(
            measure,
            true,
            Math.Round(median, MedianDecimalPlaces, MidpointRounding.AwayFromZero),
            included.Length,
            excluded,
            included[0],
            included[^1],
            $"Median over {included.Length} assessable peer(s); {excluded} excluded for a missing fact.");
    }
}

