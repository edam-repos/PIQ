using PIQ.Domain.Interfaces;

namespace PIQ.Application.Thesis;

/// <summary>
/// Orchestration contract for the review queue (WI-0076): which theses a recorded assessment has flagged, worst
/// first, with enough context to triage them.
/// </summary>
public interface IThesisReviewService
{
    /// <summary>Reads the theses that need a human decision, worst health score first.</summary>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The review queue; empty when nothing is flagged.</returns>
    Task<IReadOnlyList<ThesisReviewItemModel>> GetQueueAsync(
        int take = 50,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default <see cref="IThesisReviewService"/>. The selection is a query — the review flag is stored and indexed —
/// so the queue costs one round trip rather than a scan of every thesis in the platform.
/// </summary>
public sealed class ThesisReviewService : IThesisReviewService
{
    private readonly IThesisRepository _theses;

    /// <summary>Creates the service.</summary>
    /// <param name="theses">Thesis reads, including the review projection.</param>
    public ThesisReviewService(IThesisRepository theses)
    {
        ArgumentNullException.ThrowIfNull(theses);

        _theses = theses;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ThesisReviewItemModel>> GetQueueAsync(
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var candidates = await _theses
            .ListRequiringReviewAsync(take, cancellationToken)
            .ConfigureAwait(false);

        return candidates
            .Select(candidate => new ThesisReviewItemModel(
                candidate.ThesisId,
                candidate.OpportunityId,
                candidate.Symbol,
                candidate.ThesisStatement,
                candidate.ThesisHealthScore,
                candidate.RequiresHumanReview,
                candidate.LifecycleState,
                candidate.ContradictedCount,
                candidate.LastHealthAssessmentAt))
            .ToArray();
    }
}
