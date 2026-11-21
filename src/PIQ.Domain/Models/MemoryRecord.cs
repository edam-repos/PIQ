namespace PIQ.Domain.Models;

/// <summary>What kind of thing a memory record is (<c>WI-0033</c>).</summary>
public enum MemoryRecordKind
{
    /// <summary>Why a position or thesis ended the way it did, written after the fact.</summary>
    PostMortem = 0,

    /// <summary>A lesson learned that outlives the position that taught it.</summary>
    Lesson = 1,

    /// <summary>The narrative of what actually happened against what was expected.</summary>
    OutcomeNarrative = 2,
}

/// <summary>
/// One thing the Digital Investment Memory stores that has no home in the system of record (<c>WI-0033</c>): a
/// post-mortem, a lesson learned or an outcome narrative.
/// </summary>
/// <remarks>
/// <para>
/// <b>What this is not.</b> It is not a copy of a thesis, a score, an event or a performance row. Those facts already live
/// in SQL Server with their provenance, and the memory indexes them for search rather than re-hosting them — a second
/// copy is always the one that goes stale (<c>DEC-045</c>). This row is what nobody else keeps: the interpretation a
/// person wrote down afterwards.
/// </para>
/// <para>
/// <b>Identity.</b> <see cref="OpportunityId"/> is nullable on purpose: deleting an opportunity removes its indexed
/// projections and leaves the lesson attached to the identifier, because a lesson learned outlives the position that
/// taught it. <see cref="Symbol"/> is kept beside it so a search can still report which instrument the lesson came from
/// when the opportunity is gone.
/// </para>
/// </remarks>
public class MemoryRecord
{
    /// <summary>Authoritative identifier for the record.</summary>
    public Guid MemoryRecordId { get; set; }

    /// <summary>What kind of memory this is.</summary>
    public MemoryRecordKind Kind { get; set; }

    /// <summary>Opportunity the memory is about, when it is still known.</summary>
    public Guid? OpportunityId { get; set; }

    /// <summary>Instrument the memory came from, normalised to upper case; kept so the record survives the opportunity.</summary>
    public string Symbol { get; set; } = string.Empty;

    /// <summary>Short headline, weighted above the narrative in the search vector.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>What was learned or what happened, in the author's words.</summary>
    public string Narrative { get; set; } = string.Empty;

    /// <summary>
    /// Fingerprints of the recorded facts the narrative is about — an assessment, a health score, an attribution — as a JSON
    /// array, so the memory can be traced back to the numbers it explains (<c>DEC-036</c>). Kept as JSON because the column
    /// is a PostgreSQL <c>jsonb</c> array and a variable-length child table would imply the citations are entities.
    /// </summary>
    public string EvidenceFingerprintsJson { get; set; } = "[]";

    /// <summary>Principal that wrote the record.</summary>
    public string Author { get; set; } = string.Empty;

    /// <summary>Instant the record is about — when the lesson applied — never later than the instant it was recorded.</summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>Instant the record was written (UTC).</summary>
    public DateTime RecordedAt { get; set; }
}
