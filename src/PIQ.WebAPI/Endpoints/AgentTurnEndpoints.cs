using PIQ.AgentEngine.Audit;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The recorded agent turns read (<c>WAVE-6.1</c>, <c>WI-0306</c>): the drawer reads what the engine wrote — which role ran, what it
/// answered, which evidence it explains — instead of an empty panel.
/// </summary>
/// <remarks>
/// The read is thin on purpose: it maps the engine's record to the wire model and adds the note that says where the turns live. The
/// in-process sink keeps this process's turns and does not survive a restart; the durable writer (<c>WI-0033</c>) implements the same
/// reader, so neither the route nor the drawer changes when it arrives.
/// </remarks>
/// <summary>One recorded turn as the wire serves it (<c>WI-0306</c>).</summary>
public sealed record AgentTurnModel(
    Guid TurnId,
    Guid CorrelationId,
    string Role,
    string Sender,
    string ModelId,
    string Outcome,
    string Detail,
    string AnswerText,
    string RequestFingerprint,
    string ResponseFingerprint,
    string EvidenceFingerprint,
    Guid? OpportunityId,
    DateTimeOffset StartedAtUtc,
    double DurationMilliseconds);

/// <summary>The recorded turns, newest first, with the note that says what they are (<c>WI-0306</c>).</summary>
public sealed record AgentTurnPage(IReadOnlyList<AgentTurnModel> Turns, string Note);

public static class AgentTurnEndpoints
{
    /// <summary>What the read serves, and what it does not claim.</summary>
    public const string ReadNote =
        "These are the turns this process recorded, newest first. The sink is in-process: a restart forgets them, and the durable " +
        "writer (WI-0033) is still owed. The answer text is the explanation the engine recorded; the platform does not generate one " +
        "here, and the drawer renders it as received.";

    /// <summary>Maps <c>/api/agents/turns</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqAgentTurnEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet("/api/agents/turns", async (
                int? take,
                IAgentTurnReader reader,
                CancellationToken cancellationToken) =>
            {
                var records = await reader
                    .ReadRecentAsync(take ?? 10, cancellationToken)
                    .ConfigureAwait(false);

                var turns = records
                    .Select(record => new AgentTurnModel(
                        record.TurnId,
                        record.CorrelationId,
                        record.Role.ToString(),
                        record.Sender.ToString(),
                        record.ModelId,
                        record.Outcome.ToString(),
                        record.Detail,
                        record.AnswerText,
                        record.RequestFingerprint,
                        record.ResponseFingerprint,
                        record.EvidenceFingerprint,
                        record.OpportunityId,
                        record.StartedAtUtc,
                        Math.Round(record.DurationMilliseconds, 1)))
                    .ToArray();

                return Results.Ok(new AgentTurnPage(turns, ReadNote));
            })
            .RequireAuthorization(PiqCapabilities.AgentExecute)
            .WithTags("Agents")
            .WithName("GetAgentTurns")
            .WithSummary(
                "Reads the agent turns this process recorded, newest first: the role, the sender, the model client, the outcome and " +
                "its detail, the explanation text, the ask/answer/evidence fingerprints, the opportunity and the duration. An empty " +
                "list is a named absence with the note that says the sink is in-process. Requires the Agent.Execute capability.");

        return app;
    }
}
