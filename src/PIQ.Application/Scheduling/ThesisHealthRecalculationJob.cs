using Microsoft.Extensions.Logging;
using PIQ.Application.Thesis;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Scheduling;

/// <summary>
/// What one scheduled thesis recalculation achieved (WI-0075). A run that assessed nothing is a recorded outcome,
/// not a failure: the interesting number is how many theses needed a new assessment.
/// </summary>
/// <param name="Considered">Theses the run looked at.</param>
/// <param name="Assessed">Theses whose evidence had moved, so a new assessment was recorded.</param>
/// <param name="Unchanged">Theses whose evidence had not moved, so nothing was written.</param>
/// <param name="Flagged">Theses the run left (or newly put) under human review.</param>
/// <param name="Failures">Per-thesis failures; empty when every thesis was assessed.</param>
public sealed record ThesisRecalculationBatchResult(
    int Considered,
    int Assessed,
    int Unchanged,
    int Flagged,
    IReadOnlyList<string> Failures)
{
    /// <summary>A run that found nothing to do, which is itself a recorded outcome.</summary>
    public static ThesisRecalculationBatchResult Empty { get; } = new(0, 0, 0, 0, []);
}

/// <summary>
/// Scheduled thesis health recalculation (WI-0075). Assumption evidence arrives through ingestion and through
/// <c>POST /api/thesis/{id}/assumptions/evidence</c>; without this job the stored <c>ThesisHealthScore</c> and the
/// review flag only move when somebody asks for an assessment, so a thesis can sit contradicted and unexplored.
/// </summary>
/// <remarks>
/// The job is idempotent by evidence: the health service compares the fingerprint of the assumptions it just read
/// with the fingerprint recorded on the last assessment, and writes nothing when they match. That is what makes a
/// weekly schedule safe — a recurring job that appends an identical row every run would turn the assessment history
/// into a heartbeat and bury the contradictions it exists to surface.
/// </remarks>
public sealed class ThesisHealthRecalculationJob
{
    private readonly IThesisRepository _theses;
    private readonly IThesisHealthService _health;
    private readonly ILogger<ThesisHealthRecalculationJob> _logger;

    /// <summary>Creates the job.</summary>
    /// <param name="theses">Thesis reads, used to enumerate what to recalculate.</param>
    /// <param name="health">Health service that decides whether the evidence moved.</param>
    /// <param name="logger">Logger for per-thesis diagnostics.</param>
    public ThesisHealthRecalculationJob(
        IThesisRepository theses,
        IThesisHealthService health,
        ILogger<ThesisHealthRecalculationJob> logger)
    {
        ArgumentNullException.ThrowIfNull(theses);
        ArgumentNullException.ThrowIfNull(health);
        ArgumentNullException.ThrowIfNull(logger);

        _theses = theses;
        _health = health;
        _logger = logger;
    }

    /// <summary>Recalculates every non-retired thesis whose evidence has moved.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What the run achieved.</returns>
    public async Task<ThesisRecalculationBatchResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var thesisIds = await _theses
            .ListAssessableThesisIdsAsync(cancellationToken)
            .ConfigureAwait(false);

        // Deduplicated before counting, so "considered" means theses rather than rows the reader happened to return.
        var considered = thesisIds.Distinct().ToArray();

        var assessed = 0;
        var unchanged = 0;
        var flagged = 0;
        var failures = new List<string>();

        foreach (var thesisId in considered)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var result = await _health.RecalculateAsync(thesisId, cancellationToken).ConfigureAwait(false);

                switch (result.Outcome)
                {
                    case ThesisRecalculationOutcome.Assessed:
                        assessed++;

                        // The flag is counted after the fact, not inferred: the review queue reads the recorded
                        // flag, and this job is what keeps it current.
                        if (result.Assessment?.Thesis.RequiresHumanReview == true)
                        {
                            flagged++;
                        }

                        break;

                    case ThesisRecalculationOutcome.Unchanged:
                        unchanged++;
                        break;

                    case ThesisRecalculationOutcome.NotFound:
                        failures.Add($"{thesisId}: the thesis disappeared between listing and recalculating");
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                // One broken thesis must not stop the run: the rest of the platform's evidence still needs
                // recalculating, and the failure is reported rather than swallowed.
                failures.Add($"{thesisId}: {exception.Message}");
            }
        }

        _logger.LogInformation(
            "Thesis recalculation completed: {Considered} considered, {Assessed} assessed, {Unchanged} unchanged, " +
            "{Flagged} flagged, {Failures} failures",
            considered.Length,
            assessed,
            unchanged,
            flagged,
            failures.Count);

        return new ThesisRecalculationBatchResult(considered.Length, assessed, unchanged, flagged, failures);
    }
}
