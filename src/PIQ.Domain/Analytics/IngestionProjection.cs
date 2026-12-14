using PIQ.Domain.Connectors;

namespace PIQ.Domain.Analytics;

/// <summary>
/// What the search projection did with one ingestion (<c>WAVE-5.2</c>, <c>WI-0299</c>): the run's outcome and the sentence that
/// says how many documents of how many were written, or why none were.
/// </summary>
/// <param name="Outcome">The run's outcome, given what the projection did.</param>
/// <param name="Detail">The sentence that makes a shortfall detectable, or <c>null</c> when nothing was lost.</param>
public readonly record struct IngestionProjectionOutcome(IngestionOutcome Outcome, string? Detail);

/// <summary>
/// Decides whether an ingestion's two stores agree (<c>WAVE-5.2</c>, <c>WI-0299</c>): the canonical rows are the system of record
/// and the search documents are its projection, so a run is only wholly succeeded when the projection wrote every document the
/// payload produced.
/// </summary>
/// <remarks>
/// <para>
/// <b>The shortfall is a sentence, not a silence.</b> A projection that wrote some of the documents, or none of them, leaves the
/// run <c>PartiallySucceeded</c> with the counts in its detail — so the two stores' disagreement is recorded where a reader and an
/// operator both look, instead of being swallowed by a caller that only saw the rows.
/// </para>
/// <para>
/// <b>The canonical rows still stand.</b> The projection is derived and rebuildable; the fact is not, so a failed projection never
/// rolls back what the payload proved.
/// </para>
/// </remarks>
public static class IngestionProjectionRule
{
    /// <summary>Evaluates the projection's result.</summary>
    /// <param name="requested">How many documents the payload produced.</param>
    /// <param name="written">How many the projection wrote.</param>
    /// <param name="failure">Why the projection failed, or <c>null</c> when it returned.</param>
    /// <returns>The run's outcome and the detail that names a shortfall.</returns>
    public static IngestionProjectionOutcome Evaluate(int requested, int written, string? failure = null)
    {
        if (failure is not null)
        {
            return new(
                IngestionOutcome.PartiallySucceeded,
                $"The search projection wrote {Math.Max(0, written)} of {requested} document(s): {failure}. The canonical rows stand and the projection can be rebuilt.");
        }

        if (written < requested)
        {
            return new(
                IngestionOutcome.PartiallySucceeded,
                $"The search projection wrote {written} of {requested} document(s): the two stores disagree until the projection is rebuilt.");
        }

        return new(IngestionOutcome.Succeeded, null);
    }
}
