using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Analytics;

/// <summary>
/// The recorded sector concentration read (<c>WI-0133</c>): what a named cohort's recorded sectors concentrate into, against
/// a limit the caller sets.
/// </summary>
public interface ISectorConcentrationService
{
    /// <summary>Computes the recorded concentration of a named cohort.</summary>
    /// <param name="opportunityIds">Canonical opportunity identifiers the cohort names; already validated.</param>
    /// <param name="limitPercent">The limit to test; clamped into the platform's bounds.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The concentration, with any identifier that resolved to nothing reported beside it.</returns>
    Task<SectorConcentrationModel> GetAsync(
        IReadOnlyList<Guid> opportunityIds,
        decimal limitPercent,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Resolves a cohort and computes its recorded sector concentration (<c>WI-0133</c>, <c>DEC-106</c>).
/// </summary>
/// <remarks>
/// The service groups the <em>recorded</em> sectors and weights them on the calculator's stated basis; it reads no
/// position and invents no weight. A blank recorded sector is the unclassified group, not a dropped member.
/// </remarks>
public sealed class SectorConcentrationService : ISectorConcentrationService
{
    private readonly IPortfolioRiskRepository _cohort;

    /// <summary>Creates the service.</summary>
    /// <param name="cohort">Recorded cohort identity reader.</param>
    public SectorConcentrationService(IPortfolioRiskRepository cohort)
    {
        ArgumentNullException.ThrowIfNull(cohort);
        _cohort = cohort;
    }

    /// <inheritdoc />
    public async Task<SectorConcentrationModel> GetAsync(
        IReadOnlyList<Guid> opportunityIds,
        decimal limitPercent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(opportunityIds);

        var members = await _cohort
            .ReadCohortAsync(opportunityIds, cancellationToken)
            .ConfigureAwait(false);

        var resolved = members.Select(member => member.OpportunityId).ToHashSet();
        var missing = opportunityIds.Where(id => !resolved.Contains(id)).ToArray();

        var concentration = SectorConcentrationCalculator.Compute(members, limitPercent);

        return new SectorConcentrationModel(
            concentration.CohortSize,
            concentration.LimitPercent,
            concentration.WeightBasis,
            concentration.Sectors
                .Select(slice => new SectorConcentrationSliceModel(
                    slice.Sector,
                    slice.IsClassified,
                    slice.Members,
                    slice.Symbols,
                    slice.WeightPercent,
                    slice.ExceedsLimit))
                .ToArray(),
            concentration.BreachCount,
            concentration.EvidenceFingerprint,
            missing,
            concentration.Note);
    }
}
