using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQL Server implementation of <see cref="IThesisRepository"/> (WI-0021 … WI-0023). Change-tracking reads are
/// used for writes and untracked reads for queries, and the audit rows are staged through the same context so
/// <see cref="SaveChangesAsync"/> commits a transition and its audit row together or not at all.
/// </summary>
public sealed class ThesisRepository : IThesisRepository
{
    private readonly SqlServerDbContext _db;

    /// <summary>Creates the repository.</summary>
    /// <param name="db">Relational system of record.</param>
    public ThesisRepository(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    /// <inheritdoc />
    public async Task<InvestmentThesis?> FindByIdAsync(
        Guid thesisId,
        CancellationToken cancellationToken = default)
    {
        return await Tracked()
            .FirstOrDefaultAsync(thesis => thesis.ThesisId == thesisId, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<InvestmentThesis?> FindByOpportunityAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        return await Tracked()
            .FirstOrDefaultAsync(
                thesis => EF.Property<Guid>(thesis, "OpportunityId") == opportunityId,
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<InvestmentThesis?> ReadByOpportunityAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        return await WithChildren(_db.Theses.AsNoTracking())
            .FirstOrDefaultAsync(
                thesis => EF.Property<Guid>(thesis, "OpportunityId") == opportunityId,
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<InvestmentThesis?> ReadByIdAsync(Guid thesisId, CancellationToken cancellationToken = default)
    {
        return await WithChildren(_db.Theses.AsNoTracking())
            .FirstOrDefaultAsync(thesis => thesis.ThesisId == thesisId, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ThesisLifecycleTransition>> GetTransitionsAsync(
        Guid thesisId,
        CancellationToken cancellationToken = default)
    {
        return await _db.ThesisLifecycleTransitions
            .AsNoTracking()
            .Where(transition => transition.ThesisId == thesisId)
            .OrderBy(transition => transition.OccurredAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Guid?> GetOpportunityIdAsync(Guid thesisId, CancellationToken cancellationToken = default)
    {
        var link = await _db.Theses
            .AsNoTracking()
            .Where(thesis => thesis.ThesisId == thesisId)
            .Select(thesis => (Guid?)EF.Property<Guid>(thesis, "OpportunityId"))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return link;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ThesisHealthAssessment>> GetAssessmentsAsync(
        Guid thesisId,
        int take = 10,
        CancellationToken cancellationToken = default)
    {
        return await _db.ThesisHealthAssessments
            .AsNoTracking()
            .Where(assessment => assessment.ThesisId == thesisId)
            .OrderByDescending(assessment => assessment.AssessedAt)
            .Take(Math.Clamp(take, 1, 100))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<InvestmentThesis> AddAsync(
        InvestmentThesis thesis,
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(thesis);

        await _db.Theses.AddAsync(thesis, cancellationToken).ConfigureAwait(false);

        // The one-to-one foreign key is a shadow property, so it is stamped rather than set on the entity:
        // PIQ 05's contract carries no OpportunityId and must not grow one (DEC-006).
        _db.Entry(thesis).Property<Guid>("OpportunityId").CurrentValue = opportunityId;

        return thesis;
    }

    /// <inheritdoc />
    public async Task<ThesisLifecycleTransition> AddTransitionAsync(
        ThesisLifecycleTransition transition,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transition);

        await _db.ThesisLifecycleTransitions.AddAsync(transition, cancellationToken).ConfigureAwait(false);

        return transition;
    }

    /// <inheritdoc />
    public async Task<ThesisHealthAssessment> AddAssessmentAsync(
        ThesisHealthAssessment assessment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assessment);

        await _db.ThesisHealthAssessments.AddAsync(assessment, cancellationToken).ConfigureAwait(false);

        return assessment;
    }

    /// <inheritdoc />
    public async Task<ThesisContentRevision> AddRevisionAsync(
        ThesisContentRevision revision,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(revision);

        await _db.ThesisContentRevisions.AddAsync(revision, cancellationToken).ConfigureAwait(false);

        return revision;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ThesisContentRevision>> GetRevisionsAsync(
        Guid thesisId,
        int take = 20,
        CancellationToken cancellationToken = default)
    {
        return await _db.ThesisContentRevisions
            .AsNoTracking()
            .Where(revision => revision.ThesisId == thesisId)
            .OrderByDescending(revision => revision.OccurredAt)
            .ThenByDescending(revision => revision.RevisionId)
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ThesisContentRevision?> GetLatestRevisionAsync(
        Guid thesisId,
        CancellationToken cancellationToken = default)
    {
        return await _db.ThesisContentRevisions
            .AsNoTracking()
            .Where(revision => revision.ThesisId == thesisId)
            .OrderByDescending(revision => revision.OccurredAt)
            .ThenByDescending(revision => revision.RevisionId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ThesisReviewCandidate>> ListRequiringReviewAsync(
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        // The review flag is the recorded decision of the last assessment, so the queue asks for the flag rather
        // than re-deriving it from the score: an unassessed thesis has no score and must not appear here.
        return await (
                from thesis in _db.Theses.AsNoTracking()
                join opportunity in _db.Opportunities.AsNoTracking()
                    on EF.Property<Guid>(thesis, "OpportunityId") equals opportunity.OpportunityId
                where thesis.RequiresHumanReview
                      && thesis.LifecycleState != ThesisLifecycleState.Retired
                orderby thesis.ThesisHealthScore, thesis.LastHealthAssessmentAt descending
                select new ThesisReviewCandidate(
                    thesis.ThesisId,
                    opportunity.OpportunityId,
                    opportunity.Identity.Symbol ?? string.Empty,
                    thesis.ThesisStatement,
                    thesis.ThesisHealthScore,
                    thesis.RequiresHumanReview,
                    thesis.LifecycleState,
                    _db.ThesisHealthAssessments
                        .Where(assessment => assessment.ThesisId == thesis.ThesisId)
                        .OrderByDescending(assessment => assessment.AssessedAt)
                        .Select(assessment => assessment.ContradictedCount)
                        .FirstOrDefault(),
                    thesis.LastHealthAssessmentAt))
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> ListAssessableThesisIdsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _db.Theses
            .AsNoTracking()
            .Where(thesis => thesis.LifecycleState != ThesisLifecycleState.Retired)
            .OrderBy(thesis => thesis.ThesisId)
            .Select(thesis => thesis.ThesisId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);

    private IQueryable<InvestmentThesis> Tracked() => WithChildren(_db.Theses.AsQueryable());

    private static IQueryable<InvestmentThesis> WithChildren(IQueryable<InvestmentThesis> query) =>
        query
            .Include(thesis => thesis.Assumptions)
            .Include(thesis => thesis.Risks)
            .Include(thesis => thesis.Catalysts);
}


