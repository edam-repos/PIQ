using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Thesis;

/// <summary>
/// Default <see cref="IThesisService"/> (WI-0021). It is the only writer of thesis content: it adopts the thesis
/// row ingestion already created, enforces every invariant through <see cref="ThesisInvariants"/> before writing
/// anything, and replaces the assumption, risk and catalyst sets as a whole so a submission can never leave the
/// thesis half-updated.
/// </summary>
/// <remarks>
/// A submission that changes the body also records who changed it, which sections moved, and when (WI-0078). A
/// submission that reproduces the recorded body records nothing: the trail answers "who changed what", and an
/// unchanged resubmission changed nothing (<c>DEC-032</c>).
/// </remarks>
public sealed class ThesisService : IThesisService
{
    private const int LatestAssessmentCount = 1;
    private const int RevisionHistoryCount = 20;

    private readonly IOpportunityRepository _opportunities;
    private readonly IThesisRepository _theses;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="opportunities">Canonical opportunity reads, used to reject an unknown identifier.</param>
    /// <param name="theses">Thesis reads and writes, including its audit trails.</param>
    /// <param name="timeProvider">Clock for the recorded revision instant.</param>
    public ThesisService(
        IOpportunityRepository opportunities,
        IThesisRepository theses,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(opportunities);
        ArgumentNullException.ThrowIfNull(theses);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _opportunities = opportunities;
        _theses = theses;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<ThesisModel?> GetByOpportunityAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var thesis = await _theses.ReadByOpportunityAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        return thesis is null
            ? null
            : await BuildAsync(thesis, opportunityId, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ThesisModel?> GetByIdAsync(Guid thesisId, CancellationToken cancellationToken = default)
    {
        var thesis = await _theses.ReadByIdAsync(thesisId, cancellationToken).ConfigureAwait(false);
        if (thesis is null)
        {
            return null;
        }

        var opportunityId = await ResolveOpportunityIdAsync(thesisId, cancellationToken).ConfigureAwait(false);

        return opportunityId is null
            ? null
            : await BuildAsync(thesis, opportunityId.Value, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ThesisModel?> SubmitAsync(
        ThesisDraft draft,
        ThesisActor actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(actor);

        var violations = draft.Validate();
        if (violations.Count > 0)
        {
            throw new ThesisValidationException(violations);
        }

        var opportunity = await _opportunities
            .FindByIdAsync(draft.OpportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        // Ingestion creates the thesis row with the opportunity (WAVE-1.2). Submitting a thesis therefore adopts
        // that row; a second insert would violate the one-thesis-per-opportunity unique key, and a silent upsert
        // here would be a second write path.
        var thesis = await _theses.FindByOpportunityAsync(draft.OpportunityId, cancellationToken).ConfigureAwait(false)
                     ?? await _theses
                         .AddAsync(
                             new InvestmentThesis { ThesisId = Guid.NewGuid() },
                             draft.OpportunityId,
                             cancellationToken)
                         .ConfigureAwait(false);

        thesis.ThesisStatement = draft.ThesisStatement.Trim();
        thesis.ConfidenceScore = draft.ConfidenceScore;
        thesis.PredictabilityScore = draft.PredictabilityScore;

        ReplaceAssumptions(thesis, draft.Assumptions);
        ReplaceRisks(thesis, draft.Risks);
        ReplaceCatalysts(thesis, draft.Catalysts);

        // The digest is taken from the aggregate that is about to be stored, so the trail describes what the
        // thesis says rather than what the caller claimed to send (WI-0078).
        await RecordRevisionAsync(thesis, draft.OpportunityId, actor, cancellationToken).ConfigureAwait(false);

        await _theses.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await BuildAsync(thesis, draft.OpportunityId, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ThesisContentRevisionModel>> GetRevisionsAsync(
        Guid thesisId,
        int take = RevisionHistoryCount,
        CancellationToken cancellationToken = default)
    {
        var revisions = await _theses
            .GetRevisionsAsync(thesisId, take, cancellationToken)
            .ConfigureAwait(false);

        return revisions
            .Select(revision => new ThesisContentRevisionModel(
                revision.RevisionId,
                revision.ActorPrincipalId,
                revision.ActorName,
                revision.OccurredAt,
                revision.ChangeSummary,
                revision.AssumptionCount,
                revision.RiskCount,
                revision.CatalystCount))
            .ToArray();
    }

    /// <inheritdoc />
    public async Task<ThesisModel?> RecordAssumptionEvidenceAsync(
        Guid thesisId,
        Guid assumptionId,
        string validationStatus,
        decimal confidenceScore,
        DateTime evaluatedAt,
        CancellationToken cancellationToken = default)
    {
        var thesis = await _theses.FindByIdAsync(thesisId, cancellationToken).ConfigureAwait(false);
        if (thesis is null)
        {
            return null;
        }

        var violations = new List<string>();

        if (!AssumptionValidationStatus.IsKnown(validationStatus))
        {
            violations.Add(
                $"Assumption validation status '{validationStatus}' is not one of: " +
                string.Join(", ", AssumptionValidationStatus.All) + ".");
        }

        if (confidenceScore is < 0m or > 100m)
        {
            violations.Add("Assumption confidence must be between 0 and 100.");
        }

        var assumption = thesis.Assumptions.FirstOrDefault(candidate => candidate.AssumptionId == assumptionId);
        if (assumption is null)
        {
            violations.Add($"The thesis carries no assumption with identifier '{assumptionId}'.");
        }

        if (violations.Count > 0)
        {
            throw new ThesisValidationException(violations);
        }

        assumption!.ValidationStatus = validationStatus;
        assumption.ConfidenceScore = confidenceScore;
        assumption.LastEvaluatedDate = evaluatedAt;

        await _theses.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var opportunityId = await ResolveOpportunityIdAsync(thesisId, cancellationToken).ConfigureAwait(false);

        return opportunityId is null
            ? null
            : await BuildAsync(thesis, opportunityId.Value, cancellationToken).ConfigureAwait(false);
    }

    private async Task<ThesisModel> BuildAsync(
        InvestmentThesis thesis,
        Guid opportunityId,
        CancellationToken cancellationToken)
    {
        var transitions = await _theses
            .GetTransitionsAsync(thesis.ThesisId, cancellationToken)
            .ConfigureAwait(false);

        var assessments = await _theses
            .GetAssessmentsAsync(thesis.ThesisId, LatestAssessmentCount, cancellationToken)
            .ConfigureAwait(false);

        return ThesisModelFactory.Create(thesis, opportunityId, transitions, assessments.FirstOrDefault());
    }

    private Task<Guid?> ResolveOpportunityIdAsync(Guid thesisId, CancellationToken cancellationToken) =>
        _theses.GetOpportunityIdAsync(thesisId, cancellationToken);

    /// <summary>
    /// Records who changed the thesis body and which sections moved. An unchanged submission writes no row: the
    /// trail is a history of changes, not of requests.
    /// </summary>
    private async Task RecordRevisionAsync(
        InvestmentThesis thesis,
        Guid opportunityId,
        ThesisActor actor,
        CancellationToken cancellationToken)
    {
        var snapshot = ThesisContentRevisions.Snapshot(thesis);
        var previous = await _theses
            .GetLatestRevisionAsync(thesis.ThesisId, cancellationToken)
            .ConfigureAwait(false);

        var summary = ThesisContentRevisions.Summarize(previous, snapshot);
        if (ThesisContentRevisions.IsUnchanged(summary))
        {
            return;
        }

        await _theses
            .AddRevisionAsync(
                new ThesisContentRevision
                {
                    RevisionId = Guid.NewGuid(),
                    ThesisId = thesis.ThesisId,
                    OpportunityId = opportunityId,
                    ActorPrincipalId = actor.PrincipalId,
                    ActorName = actor.Name,
                    OccurredAt = _timeProvider.GetUtcNow().UtcDateTime,
                    StatementFingerprint = snapshot.StatementFingerprint,
                    AssumptionsFingerprint = snapshot.AssumptionsFingerprint,
                    RisksFingerprint = snapshot.RisksFingerprint,
                    CatalystsFingerprint = snapshot.CatalystsFingerprint,
                    ChangeSummary = summary,
                    AssumptionCount = snapshot.AssumptionCount,
                    RiskCount = snapshot.RiskCount,
                    CatalystCount = snapshot.CatalystCount,
                },
                cancellationToken)
            .ConfigureAwait(false);
    }

    private static void ReplaceAssumptions(InvestmentThesis thesis, IReadOnlyList<AssumptionDraft> drafts)
    {
        // Assumptions are reconciled by identity, not cleared and re-added. Their primary key is
        // AssumptionId (EF's <type>Id convention makes it the owned key), so an owned row added through the
        // navigation with an already-set key is read as an *existing* row and EF issues an UPDATE for it — which
        // affects no rows and fails the save. A new assumption therefore enters with an unset key and the model
        // generates one; ids the caller does send are honoured only where a row already carries them.
        var recorded = thesis.Assumptions.ToDictionary(assumption => assumption.AssumptionId);
        var retained = new HashSet<Guid>();

        foreach (var draft in drafts)
        {
            if (draft.AssumptionId is { } id && id != Guid.Empty && recorded.TryGetValue(id, out var existing))
            {
                existing.Statement = draft.Statement.Trim();
                existing.ValidationStatus = draft.ValidationStatus;
                existing.ConfidenceScore = draft.ConfidenceScore;
                existing.LastEvaluatedDate = draft.LastEvaluatedDate;
                retained.Add(id);

                continue;
            }

            thesis.Assumptions.Add(new Assumption
            {
                Statement = draft.Statement.Trim(),
                ValidationStatus = draft.ValidationStatus,
                ConfidenceScore = draft.ConfidenceScore,
                LastEvaluatedDate = draft.LastEvaluatedDate,
            });
        }

        // Anything recorded before but absent from the submission leaves the thesis; owned rows are deleted with
        // their owner, so removing it from the collection is the delete.
        foreach (var stale in recorded.Keys.Where(id => !retained.Contains(id)).ToArray())
        {
            thesis.Assumptions.Remove(recorded[stale]);
        }
    }

    private static void ReplaceRisks(InvestmentThesis thesis, IReadOnlyList<RiskFactorDraft> drafts)
    {
        thesis.Risks.Clear();

        foreach (var draft in drafts)
        {
            thesis.Risks.Add(new RiskFactor
            {
                Name = draft.Name.Trim(),
                Description = draft.Description,
                Severity = draft.Severity,
                ProbabilityPercent = draft.ProbabilityPercent,
                Mitigation = draft.Mitigation,
            });
        }
    }

    private static void ReplaceCatalysts(InvestmentThesis thesis, IReadOnlyList<CatalystDraft> drafts)
    {
        thesis.Catalysts.Clear();

        foreach (var draft in drafts)
        {
            thesis.Catalysts.Add(new Catalyst
            {
                Name = draft.Name.Trim(),
                Description = draft.Description,
                ExpectedDate = draft.ExpectedDate,
                PotentialImpact = draft.PotentialImpact,
            });
        }
    }
}
