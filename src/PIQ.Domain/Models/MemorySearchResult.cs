namespace PIQ.Domain.Models;

/// <summary>Where a memory search hit came from (<c>WI-0033</c>).</summary>
public enum MemorySourceKind
{
    /// <summary>What the platform stores that has no other home: a post-mortem, a lesson or an outcome narrative.</summary>
    MemoryRecord = 0,

    /// <summary>An indexed fact — news, a filing, a transcript — that the memory projects but does not own (<c>DEC-045</c>).</summary>
    IndexedDocument = 1,
}

/// <summary>
/// One ranked hit from the Digital Investment Memory (<c>WI-0033</c>): an identifier, where it came from, a highlighted
/// snippet and the opportunity it belongs to.
/// </summary>
/// <remarks>
/// The hit is a projection, not the fact: a reader loads the live row by <see cref="Id"/> and the source that owns it, so a
/// search can never be the place a stale number is read from (<c>DEC-045</c>).
/// </remarks>
/// <param name="ReferenceId">Identifier of the memory record or of the indexed document.</param>
/// <param name="Source">Which store owns the identifier.</param>
/// <param name="Title">Headline of the record or document.</param>
/// <param name="Snippet">Highlighted fragment around the match, with <c>&lt;mark&gt;</c> delimiters.</param>
/// <param name="Rank">Relevance the <c>tsvector</c> ranking produced; higher is a better match.</param>
/// <param name="OpportunityId">Opportunity the hit belongs to, when it is still known.</param>
/// <param name="OccurredAt">When the record was written or the document was published.</param>
public sealed record MemorySearchResult(
    Guid ReferenceId,
    MemorySourceKind Source,
    string Title,
    string Snippet,
    float Rank,
    Guid? OpportunityId,
    DateTime OccurredAt);

