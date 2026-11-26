using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Analytics;

/// <summary>
/// The recorded correlation read (<c>WI-0132</c>): the pairwise coefficient the platform computes over a named cohort's
/// recorded bars.
/// </summary>
public interface ICorrelationService
{
    /// <summary>Computes the correlation matrix of a named cohort.</summary>
    /// <param name="opportunityIds">Canonical opportunity identifiers the cohort names; already validated.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The matrix, with any identifier that resolved to nothing reported beside it.</returns>
    Task<CorrelationMatrixModel> GetAsync(
        IReadOnlyList<Guid> opportunityIds,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Resolves a cohort and computes its recorded correlation matrix (<c>WI-0132</c>, <c>DEC-107</c>).
/// </summary>
/// <remarks>
/// The service reads the cohort's recorded identities and each member's recorded history, then hands both to the pure
/// <see cref="CorrelationMatrixCalculator"/>; it derives no coefficient of its own. An identifier that resolves to nothing
/// is reported in <see cref="CorrelationMatrixModel.MissingOpportunityIds"/> and contributes to no pair.
/// </remarks>
public sealed class CorrelationService : ICorrelationService
{
    private readonly IPortfolioRiskRepository _cohort;
    private readonly IOpportunityBarRepository _bars;

    /// <summary>Creates the service.</summary>
    /// <param name="cohort">Recorded cohort identity reader.</param>
    /// <param name="bars">Recorded bar history reader.</param>
    public CorrelationService(IPortfolioRiskRepository cohort, IOpportunityBarRepository bars)
    {
        ArgumentNullException.ThrowIfNull(cohort);
        ArgumentNullException.ThrowIfNull(bars);

        _cohort = cohort;
        _bars = bars;
    }

    /// <inheritdoc />
    public async Task<CorrelationMatrixModel> GetAsync(
        IReadOnlyList<Guid> opportunityIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(opportunityIds);

        var members = await _cohort
            .ReadCohortAsync(opportunityIds, cancellationToken)
            .ConfigureAwait(false);

        var resolved = members.Select(member => member.OpportunityId).ToHashSet();
        var missing = opportunityIds.Where(id => !resolved.Contains(id)).ToArray();

        var series = new List<RecordedBarSeries>(members.Count);

        foreach (var member in members)
        {
            var recorded = await _bars
                .ReadAllAsync(member.OpportunityId, cancellationToken)
                .ConfigureAwait(false);

            if (recorded is not null)
            {
                series.Add(recorded);
            }
        }

        var matrix = CorrelationMatrixCalculator.Compute(series);

        return new CorrelationMatrixModel(
            matrix.Members,
            matrix.Pairs
                .Select(pair => new CorrelationPairModel(
                    pair.FirstSymbol,
                    pair.SecondSymbol,
                    pair.SessionsUsed,
                    pair.FirstSession,
                    pair.LastSession,
                    pair.Coefficient,
                    pair.Note,
                    pair.EvidenceFingerprint))
                .ToArray(),
            matrix.MinimumSessions,
            matrix.EvidenceFingerprint,
            matrix.Note,
            missing);
    }
}
