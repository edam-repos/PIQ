using System.Security.Claims;
using PIQ.Application.Memory;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Contracts;

/// <summary>Request body for recording a Digital Investment Memory record (<c>WI-0033</c>).</summary>
/// <param name="Kind">Post-mortem, lesson or outcome narrative.</param>
/// <param name="OpportunityId">Opportunity the memory is about, when the caller knows one.</param>
/// <param name="Symbol">Instrument the memory came from; required when no opportunity is named.</param>
/// <param name="Title">Headline of the memory.</param>
/// <param name="Narrative">What was learned or what actually happened.</param>
/// <param name="EvidenceFingerprints">Fingerprints of the recorded facts the narrative explains.</param>
/// <param name="OccurredAt">When the memory applies; the platform supplies the instant when omitted.</param>
public sealed record MemoryRecordSubmission(
    MemoryRecordKind Kind,
    Guid? OpportunityId,
    string? Symbol,
    string? Title,
    string? Narrative,
    IReadOnlyList<string>? EvidenceFingerprints = null,
    DateTime? OccurredAt = null);

/// <summary>Response body for a recorded memory (<c>WI-0033</c>).</summary>
/// <param name="MemoryRecordId">Identity of the stored record.</param>
/// <param name="Kind">What kind of memory it is.</param>
/// <param name="OpportunityId">Opportunity it is about, when it named one.</param>
/// <param name="Symbol">Instrument it came from.</param>
/// <param name="Title">Headline.</param>
/// <param name="Author">Principal that wrote it.</param>
/// <param name="OccurredAt">When it applies.</param>
/// <param name="RecordedAt">When it was recorded.</param>
/// <param name="EvidenceFingerprints">Fingerprints of the facts it explains.</param>
public sealed record MemoryRecordResponse(
    Guid MemoryRecordId,
    MemoryRecordKind Kind,
    Guid? OpportunityId,
    string Symbol,
    string Title,
    string Author,
    DateTime OccurredAt,
    DateTime RecordedAt,
    IReadOnlyList<string> EvidenceFingerprints)
{
    /// <summary>Projects a stored record onto the wire.</summary>
    /// <param name="record">The stored record.</param>
    /// <returns>The response body.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="record"/> is null.</exception>
    public static MemoryRecordResponse FromRecord(MemoryRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        return new MemoryRecordResponse(
            record.MemoryRecordId,
            record.Kind,
            record.OpportunityId,
            record.Symbol,
            record.Title,
            record.Author,
            record.OccurredAt,
            record.RecordedAt,
            System.Text.Json.JsonSerializer.Deserialize<string[]>(record.EvidenceFingerprintsJson) ?? []);
    }
}

/// <summary>Response body for a memory search (<c>WI-0033</c>).</summary>
/// <param name="Query">What was searched for.</param>
/// <param name="Results">Ranked hits, best match first.</param>
/// <param name="Note">What an empty result means, in words a caller can read.</param>
public sealed record MemorySearchResponse(
    string Query,
    IReadOnlyList<MemorySearchResult> Results,
    string? Note);

/// <summary>Endpoint mapping for the Digital Investment Memory (<c>WI-0033</c>).</summary>
public static class MemoryEndpoints
{
    /// <summary>Maps <c>/api/memory</c>.</summary>
    /// <param name="endpoints">Endpoint route builder to extend.</param>
    /// <returns>The same builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="endpoints"/> is null.</exception>
    public static IEndpointRouteBuilder MapPiqMemoryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var memory = endpoints.MapGroup("/api/memory").WithTags("Memory");

        memory.MapPost("/records", async (
                MemoryRecordSubmission? submission,
                IMemoryService service,
                ClaimsPrincipal caller,
                CancellationToken cancellationToken) =>
            {
                if (submission is null)
                {
                    return Results.BadRequest(new { reason = "A memory record needs a body." });
                }

                var draft = new MemoryRecordDraft(
                    submission.Kind,
                    submission.OpportunityId,
                    submission.Symbol,
                    submission.Title,
                    submission.Narrative,
                    submission.EvidenceFingerprints,
                    submission.OccurredAt);

                // The author is the canonical principal's name, not whatever the token's Identity happened to carry: the
                // record is attributed the same way every other write on the platform is.
                var author = caller.ToSecurityPrincipal().Name;

                var validation = await service
                    .RecordAsync(draft, author, cancellationToken)
                    .ConfigureAwait(false);

                return validation.IsValid
                    ? Results.Created(
                        $"/api/memory/records/{validation.Record!.MemoryRecordId}",
                        MemoryRecordResponse.FromRecord(validation.Record))
                    : Results.BadRequest(new { reason = validation.Reason });
            })
            .RequireAuthorization(PiqCapabilities.ThesisModify)
            .WithName("RecordMemory")
            .WithSummary(
                "Records a post-mortem, a lesson learned or an outcome narrative. Needs Thesis.Modify: writing down what was learned is authoring knowledge, not reading it.");

        memory.MapGet("/records/{memoryRecordId:guid}", async (
                Guid memoryRecordId,
                IMemoryService service,
                CancellationToken cancellationToken) =>
            {
                var record = await service.FindAsync(memoryRecordId, cancellationToken).ConfigureAwait(false);

                return record is null
                    ? Results.NotFound(new { reason = "No memory record carries that identity." })
                    : Results.Ok(MemoryRecordResponse.FromRecord(record));
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetMemoryRecord")
            .WithSummary("Reads one memory record. Requires Opportunity.Read.");

        memory.MapGet("/search", async (
                string? q,
                Guid? opportunityId,
                MemoryRecordKind? kind,
                int? take,
                IMemoryService service,
                CancellationToken cancellationToken) =>
            {
                if (string.IsNullOrWhiteSpace(q))
                {
                    return Results.Ok(new MemorySearchResponse(
                        string.Empty,
                        [],
                        "Supply a 'q' search term. The memory is searched through PostgreSQL tsvector, across the records the platform wrote down and the facts it indexed."));
                }

                var query = new MemorySearchQuery(q, take ?? 20, opportunityId, kind);
                var results = await service.SearchAsync(query, cancellationToken).ConfigureAwait(false);

                return Results.Ok(new MemorySearchResponse(
                    query.Query,
                    results,
                    results.Count == 0
                        ? "Nothing in the memory matches. An empty result is a fact: the platform has recorded nothing like it, and no analogue is the honest answer."
                        : null));
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("SearchMemory")
            .WithSummary(
                "Ranked Digital Investment Memory search over written-down lessons and indexed facts. Requires Opportunity.Read.");

        return endpoints;
    }
}
