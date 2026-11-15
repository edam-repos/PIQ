using PIQ.Domain.Search;

namespace PIQ.WebAPI.Contracts;

/// <summary>
/// Response returned by the knowledge search endpoint. <paramref name="Note"/> explains an empty result
/// set rather than leaving the caller to guess.
/// </summary>
/// <param name="Query">The query term that was evaluated.</param>
/// <param name="Results">Ranked matches, most relevant first.</param>
/// <param name="Note">Optional explanation, for example that the index is not yet populated.</param>
public sealed record KnowledgeSearchResponse(
    string Query,
    IReadOnlyList<KnowledgeSearchResult> Results,
    string? Note);
