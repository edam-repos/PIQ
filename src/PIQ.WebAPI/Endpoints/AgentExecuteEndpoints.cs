using PIQ.AgentEngine;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Bus;
using PIQ.AgentEngine.Channels;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The agent execution route (<c>WAVE-6.1</c>, <c>WI-0327</c>): it raises a request **from the platform**, publishes it, and awaits the
/// recorded turn — so a caller who holds <c>Agent.Execute</c> can turn an objective into an answer instead of a <c>501</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>The platform is a sender, not an agent.</b> An envelope is raised from one role to another, and the platform had no identity to
/// raise one from; <see cref="PiqAgentRole.Platform"/> is that identity. It runs no turn and holds no tool, so a request cannot be
/// addressed to it and a caller cannot use it to impersonate a role.
/// </para>
/// <para>
/// <b>The answer is awaited as a recorded fact, not as a bus reply.</b> The route polls <see cref="IAgentTurnReader"/> for the turn with
/// its correlation: a recorded turn is what the drawer reads and what survives a slow reply, and polling cannot steal another caller's
/// reply the way a shared reply queue would.
/// </para>
/// <para>
/// <b>Every refusal is named.</b> The engine switched off, the loop switched off, a platform-addressed request, a refused turn (its
/// budget spent) and a timeout each answer their own status and sentence — none of them is a silent wait.
/// </para>
/// </remarks>
public static class AgentExecuteEndpoints
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>Request body: the role to ask and the objective to put to it.</summary>
    /// <param name="AgentRole">Agent role to invoke; the platform role is refused.</param>
    /// <param name="Objective">Analytical objective handed to the agent.</param>
    public sealed record AgentExecuteRequest(PiqAgentRole AgentRole, string Objective);

    /// <summary>What the route answers when a turn really ran (<c>WI-0327</c>).</summary>
    /// <param name="TurnId">The recorded turn.</param>
    /// <param name="CorrelationId">Conversation the turn belongs to.</param>
    /// <param name="Role">Role that ran the turn.</param>
    /// <param name="Outcome"><c>Completed</c>, <c>Failed</c>, <c>Refused</c> or <c>Cancelled</c>.</param>
    /// <param name="Detail">Why the turn ended as it did.</param>
    /// <param name="AnswerText">The explanation, when the turn produced one.</param>
    /// <param name="EvidenceFingerprint">Fingerprint of the recorded fact the answer explains.</param>
    /// <param name="DurationMilliseconds">How long the turn took.</param>
    public sealed record AgentExecuteResult(
        Guid TurnId,
        Guid CorrelationId,
        string Role,
        string Outcome,
        string Detail,
        string AnswerText,
        string EvidenceFingerprint,
        double DurationMilliseconds);

    /// <summary>Maps <c>POST /api/agents/execute</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqAgentExecuteEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPost("/api/agents/execute", async (
                AgentExecuteRequest request,
                IAgentMessageBus bus,
                IAgentTurnReader reader,
                AgentOptions options,
                TimeProvider timeProvider,
                CancellationToken cancellationToken) =>
            {
                if (request.AgentRole == PiqAgentRole.Platform)
                {
                    return Results.Problem(
                        title: "The platform does not run turns",
                        detail: "The platform role raises requests; it has no contract, no tools and no turn. Address an agent role.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                if (!options.Enabled)
                {
                    return Results.Problem(
                        title: "The agent engine is disabled",
                        detail: $"{AgentOptions.SectionName}:Enabled is false, so no role drains its inbox and no turn could run. A refusal is named rather than waited out.",
                        statusCode: StatusCodes.Status503ServiceUnavailable);
                }

                if (!options.TurnLoopEnabled)
                {
                    return Results.Problem(
                        title: "The turn loop is off in this host",
                        detail: $"{AgentOptions.SectionName}:TurnLoop is false: the engine is composed but no role's inbox is drained here, so the request would never be answered.",
                        statusCode: StatusCodes.Status503ServiceUnavailable);
                }

                if (string.IsNullOrWhiteSpace(request.Objective))
                {
                    return Results.Problem(
                        title: "An objective is required",
                        detail: "The request carries no objective for the role to explain.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                var correlation = Guid.NewGuid();

                await bus.PublishAsync(
                        AgentMessageEnvelope.Request(
                            PiqAgentRole.Platform,
                            request.AgentRole,
                            correlation,
                            request.Objective.Trim(),
                            string.Empty),
                        cancellationToken)
                    .ConfigureAwait(false);

                var deadline = timeProvider.GetUtcNow().AddSeconds(Math.Max(1, options.TurnTimeoutSeconds) + 5);
                AgentTurnRecord? recorded = null;

                while (timeProvider.GetUtcNow() < deadline)
                {
                    var recent = await reader.ReadRecentAsync(50, cancellationToken).ConfigureAwait(false);
                    recorded = recent.FirstOrDefault(turn => turn.CorrelationId == correlation);

                    if (recorded is not null)
                    {
                        break;
                    }

                    await Task.Delay(PollInterval, timeProvider, cancellationToken).ConfigureAwait(false);
                }

                if (recorded is null)
                {
                    return Results.Problem(
                        title: "No turn was recorded within the wait",
                        detail: $"The request was published and no role recorded a turn for correlation {correlation} within {Math.Max(1, options.TurnTimeoutSeconds) + 5} second(s). The loop may be draining a different role, or a failure was recorded elsewhere.",
                        statusCode: StatusCodes.Status504GatewayTimeout);
                }

                var result = new AgentExecuteResult(
                    recorded.TurnId,
                    recorded.CorrelationId,
                    recorded.Role.ToString(),
                    recorded.Outcome.ToString(),
                    recorded.Detail,
                    recorded.AnswerText,
                    recorded.EvidenceFingerprint,
                    Math.Round(recorded.DurationMilliseconds, 1));

                return recorded.Outcome switch
                {
                    AgentTurnOutcome.Completed => Results.Ok(result),
                    AgentTurnOutcome.Refused => Results.Problem(
                        title: "The turn was refused",
                        detail: recorded.Detail,
                        statusCode: StatusCodes.Status409Conflict),
                    _ => Results.Problem(
                        title: "The turn did not complete",
                        detail: recorded.Detail,
                        statusCode: StatusCodes.Status502BadGateway),
                };
            })
            .RequireAuthorization(PiqCapabilities.AgentExecute)
            .WithTags("Agents")
            .WithName("ExecuteAgent")
            .WithSummary(
                "Runs one agent turn: publishes a request from the platform to the named role, awaits the recorded turn (bounded by the " +
                "turn timeout plus five seconds) and answers its explanation, evidence fingerprint and duration. A platform-addressed " +
                "request is 400, a disabled engine or loop is 503, a refused turn (budget) is 409 with its detail, a failed turn is 502, " +
                "and an unanswered request is 504 naming the wait. Requires the Agent.Execute capability.");

        return app;
    }
}
