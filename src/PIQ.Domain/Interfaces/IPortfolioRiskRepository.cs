using PIQ.Domain.Analytics;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Resolves a named set of recorded opportunities for the risk analytical reads (<c>WI-0132</c>, <c>WI-0133</c>): the
/// canonical identity fields a cohort read groups by.
/// </summary>
/// <remarks>
/// The platform records no portfolio and no position, so a "portfolio" is a cohort the caller names by opportunity id
/// (<c>DEC-106</c>). This read resolves those ids to their recorded tickers and sectors; an id that resolves to nothing is
/// absent from the result and is reported by the caller, never invented.
/// </remarks>
public interface IPortfolioRiskRepository
{
    /// <summary>Reads the recorded identity of each requested opportunity that exists.</summary>
    /// <param name="opportunityIds">Canonical opportunity identifiers the cohort names.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// One member per recorded opportunity, sorted by ticker; an id with no recorded opportunity is missing from the list
    /// rather than returned with placeholder values.
    /// </returns>
    Task<IReadOnlyList<RecordedCohortMember>> ReadCohortAsync(
        IReadOnlyCollection<Guid> opportunityIds,
        CancellationToken cancellationToken = default);
}
