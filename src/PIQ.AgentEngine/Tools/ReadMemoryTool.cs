using System.Globalization;
using PIQ.AgentEngine.Guardrails;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Search;

namespace PIQ.AgentEngine.Tools;

/// <summary>
/// Searches the knowledge projection for what the platform has already recorded (<c>WI-0031</c>): the ranked
/// <c>tsvector</c> matches over news, filings and transcripts, scoped to one opportunity when the call names one.
/// </summary>
/// <remarks>
/// This is the Historian's tool — "have we seen something like this before" — and the one every role may use when it has
/// no record of its own to read. It returns titles, sources, dates and the ranked snippet; the tool reads the projection,
/// never the open internet.
/// </remarks>
public sealed class ReadMemoryTool : IAgentReadTool
{
    private const int MaximumResults = 20;

    private readonly IKnowledgeSearchRepository _search;

    /// <summary>Creates the tool.</summary>
    /// <param name="search">Ranked full-text search over the knowledge projection.</param>
    /// <exception cref="ArgumentNullException"><paramref name="search"/> is null.</exception>
    public ReadMemoryTool(IKnowledgeSearchRepository search)
    {
        ArgumentNullException.ThrowIfNull(search);

        _search = search;
    }

    /// <inheritdoc />
    public string Name => AgentToolNames.ReadMemory;

    /// <inheritdoc />
    public string Description =>
        "Searches the recorded knowledge projection — news, filings and transcripts — for documents matching the query, optionally scoped to one opportunity.";

    /// <inheritdoc />
    public async ValueTask<AgentToolResult> ReadAsync(
        AgentToolCall call,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(call);

        var query = AgentToolArguments.GetQuery(call);

        if (string.IsNullOrWhiteSpace(query))
        {
            return AgentToolResult.NotFound(
                call,
                "The call named no query, and a memory search needs something to search for.");
        }

        Guid? opportunityId = Guid.TryParse(
            call.Arguments.TryGetValue("opportunityId", out var raw) ? raw : null,
            out var parsed) && parsed != Guid.Empty
            ? parsed
            : null;

        var results = await _search
            .SearchAsync(
                new KnowledgeSearchQuery(query, Math.Min(AgentToolArguments.GetTake(call), MaximumResults), null, opportunityId),
                cancellationToken)
            .ConfigureAwait(false);

        if (results.Count == 0)
        {
            return AgentToolResult.NotFound(
                call,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Nothing in the recorded knowledge projection matches '{query}'. An empty result is a fact: the platform has not recorded anything like it."));
        }

        var evidence = results
            .Select(result => string.Create(
                CultureInfo.InvariantCulture,
                $"{result.PublishedAt:yyyy-MM-dd} {result.SourceType} '{result.Title}' ranked {result.Rank:0.###}: {result.Headline}"))
            .ToList();

        return AgentToolResult.Answered(call, evidence, AgentGuardrail.EvidenceFingerprint(Name, evidence));
    }
}
