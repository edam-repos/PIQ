using System.Text.RegularExpressions;
using PIQ.Domain.Models;

namespace PIQ.Client.Shared;

/// <summary>
/// One ranked hit of <c>GET /api/memory/search</c> as the API serves it (<c>WI-0033</c>), which the client binds before it
/// projects. The shape mirrors the route's body exactly; <see cref="Source"/> arrives as a name (<c>PiqClientJson</c>).
/// </summary>
/// <param name="ReferenceId">Identifier of the memory record or of the indexed document.</param>
/// <param name="Source">Which store owns the identifier: a memory record or an indexed document.</param>
/// <param name="Title">Headline of the record or document.</param>
/// <param name="Snippet">Fragment around the match, with <c>&lt;mark&gt;</c> delimiters.</param>
/// <param name="Rank">Relevance the <c>tsvector</c> ranking produced; higher is a better match.</param>
/// <param name="OpportunityId">Opportunity the hit belongs to, when it is still known.</param>
/// <param name="OccurredAt">When the record was written or the document was published.</param>
public sealed record PiqMemorySearchHit(
    Guid ReferenceId,
    MemorySourceKind Source,
    string Title,
    string Snippet,
    float Rank,
    Guid? OpportunityId,
    DateTime OccurredAt);

/// <summary>What <c>GET /api/memory/search</c> answers: the query, the ranked hits and, when nothing matched, the platform's note.</summary>
/// <param name="Query">What was searched for.</param>
/// <param name="Results">Ranked hits, best match first.</param>
/// <param name="Note">What an empty result means, in the platform's words.</param>
public sealed record PiqMemorySearchResponse(
    string Query,
    IReadOnlyList<PiqMemorySearchHit> Results,
    string? Note);

/// <summary>
/// One memory record as <c>GET /api/memory/records/{id}</c> serves it (<c>WI-0033</c>): the metadata and the evidence
/// fingerprints, without the narrative body — which the route does not carry (<c>WI-0115</c>).
/// </summary>
/// <param name="MemoryRecordId">Identity of the stored record.</param>
/// <param name="Kind">What kind of memory it is.</param>
/// <param name="OpportunityId">Opportunity it is about, when it named one.</param>
/// <param name="Symbol">Instrument it came from.</param>
/// <param name="Title">Headline.</param>
/// <param name="Author">Principal that wrote it.</param>
/// <param name="OccurredAt">When it applies.</param>
/// <param name="RecordedAt">When it was recorded.</param>
/// <param name="EvidenceFingerprints">Fingerprints of the recorded facts it explains.</param>
public sealed record PiqMemoryRecord(
    Guid MemoryRecordId,
    MemoryRecordKind Kind,
    Guid? OpportunityId,
    string Symbol,
    string Title,
    string Author,
    DateTime OccurredAt,
    DateTime RecordedAt,
    IReadOnlyList<string> EvidenceFingerprints);

/// <summary>One ranked memory hit as Workbench 4 renders it (<c>WI-0044</c>, <c>DEC-094</c>).</summary>
/// <param name="ReferenceId">Identifier of the record or document behind the hit.</param>
/// <param name="Source">Which store owns the identifier.</param>
/// <param name="SourceLabel">The store's name in words, for the column beside the title.</param>
/// <param name="Title">Headline, as served. A blank headline stays blank; the view names it.</param>
/// <param name="Snippet">The matched fragment as plain text: mark delimiters removed, entities decoded.</param>
/// <param name="Rank">The platform's ranking score, unchanged and unsorted.</param>
/// <param name="OpportunityId">Opportunity the hit belongs to, when the platform still knows one.</param>
/// <param name="OccurredAt">When the record was written or the document published.</param>
public sealed record PiqMemoryHit(
    Guid ReferenceId,
    MemorySourceKind Source,
    string SourceLabel,
    string Title,
    string Snippet,
    float Rank,
    Guid? OpportunityId,
    DateTime OccurredAt);

/// <summary>
/// Workbench 4's projection of the Digital Investment Memory search (<c>WI-0044</c>, <c>DEC-094</c>).
/// </summary>
/// <remarks>
/// <para>
/// Two rules live here rather than in a component. <b>The order is the platform's:</b> the hits arrive ranked by
/// PostgreSQL's <c>tsvector</c> relevance and are projected without being re-sorted, because a client that re-ranked them
/// would be answering a question the platform already answered.
/// </para>
/// <para>
/// <b>The snippet is text, never markup.</b> The route delimits its matched fragment with <c>&lt;mark&gt;</c> tags, so the
/// projection removes those delimiters and decodes the five XML entities exactly once; everything else — including an
/// angle bracket a record's own narrative contains — is left as the characters it is. The result is rendered by Razor as
/// text, which escapes it, so a memory that mentions <c>&lt;script&gt;</c> is displayed rather than executed.
/// </para>
/// </remarks>
public static class PiqMemorySearch
{
    private static readonly Regex MarkDelimiter = new(
        @"<\s*/?\s*mark\s*>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(200));

    private static readonly Regex EncodedEntity = new(
        @"&(?<entity>lt|gt|amp|quot|apos|#39);",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(200));

    /// <summary>The label for a memory record's kind, as the platform names it.</summary>
    /// <param name="kind">Recorded kind.</param>
    /// <returns>The kind's name in words.</returns>
    public static string KindLabel(MemoryRecordKind kind) => kind switch
    {
        MemoryRecordKind.PostMortem => "Post-mortem",
        MemoryRecordKind.Lesson => "Lesson learned",
        MemoryRecordKind.OutcomeNarrative => "Outcome narrative",
        _ => kind.ToString(),
    };

    /// <summary>The label for where a hit came from.</summary>
    /// <param name="source">Which store owns the identifier.</param>
    /// <returns>The store's name in words.</returns>
    public static string SourceLabel(MemorySourceKind source) => source switch
    {
        MemorySourceKind.MemoryRecord => "Memory record",
        MemorySourceKind.IndexedDocument => "Indexed document",
        _ => source.ToString(),
    };

    /// <summary>Projects the served search into its hits, or into nothing when nothing was served.</summary>
    /// <param name="response">The served search, or <c>null</c> when the read failed.</param>
    /// <returns>One hit per served result, in the platform's ranking order.</returns>
    public static IReadOnlyList<PiqMemoryHit> From(PiqMemorySearchResponse? response)
    {
        if (response is null || response.Results.Count == 0)
        {
            return [];
        }

        var hits = new List<PiqMemoryHit>(response.Results.Count);

        foreach (var result in response.Results)
        {
            hits.Add(new PiqMemoryHit(
                result.ReferenceId,
                result.Source,
                SourceLabel(result.Source),
                result.Title,
                PlainSnippet(result.Snippet),
                result.Rank,
                result.OpportunityId,
                result.OccurredAt));
        }

        return hits;
    }

    /// <summary>
    /// Turns a served snippet into plain text: the <c>&lt;mark&gt;</c> delimiters are removed, the XML entities the
    /// platform escapes are decoded once, and nothing is re-interpreted as markup.
    /// </summary>
    /// <param name="snippet">The snippet as served, with its highlight delimiters.</param>
    /// <returns>The matched fragment as plain text; empty when there is nothing to show.</returns>
    public static string PlainSnippet(string? snippet)
    {
        if (string.IsNullOrWhiteSpace(snippet))
        {
            return string.Empty;
        }

        var withoutMarks = MarkDelimiter.Replace(snippet, string.Empty);

        // One pass, so "&amp;lt;" becomes "&lt;" and not "<": decoding twice would let a record's text become markup.
        return EncodedEntity.Replace(withoutMarks, match => match.Groups["entity"].Value.ToUpperInvariant() switch
        {
            "LT" => "<",
            "GT" => ">",
            "AMP" => "&",
            "QUOT" => "\"",
            "APOS" or "#39" => "'",
            _ => match.Value,
        });
    }
}
