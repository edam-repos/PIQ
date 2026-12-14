using PIQ.Domain.Analytics;

namespace PIQ.Application.Analytics;

/// <summary>
/// Builds the medians a multiples calculator may apply from the cohort read (<c>WAVE-4.4</c>, <c>WI-0246</c>,
/// <c>DEC-183</c>).
/// </summary>
/// <remarks>
/// The calculator is handed the <b>medians</b>, never the peers, so it cannot derive a median of its own and disagree with the
/// cohort the reader is looking at. When the current assumption set names peers, those are the cohort and their medians are the
/// ones applied (<c>WI-0261</c>); otherwise the tracked cohort's three medians travel.
/// </remarks>
public static class PeerMultipleSetBuilder
{
    /// <summary>Reads the medians out of a cohort read.</summary>
    /// <param name="cohort">The cohort the read produced.</param>
    /// <returns>A set carrying one median per measure and the cohort's basis.</returns>
    /// <exception cref="ArgumentNullException">The cohort is null.</exception>
    public static PeerMultipleSet From(ValuationCohortModel cohort)
    {
        ArgumentNullException.ThrowIfNull(cohort);

        IReadOnlyList<PeerMultipleMedian> medians = cohort.AuthoredPeers.Count > 0
            ? cohort.AuthoredMedians
            : [cohort.Pe, cohort.Ps, cohort.Ebitda];

        return new PeerMultipleSet(cohort.Basis, medians);
    }
}
