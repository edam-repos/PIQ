using System.Runtime.CompilerServices;
using PIQ.AgentEngine.Runtime;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Bus;

/// <summary>
/// The turn loop for one role over the message bus (<c>WI-0122</c>, <c>DEC-100</c>): drains that role's inbox, runs each
/// request through the same <see cref="AgentTurnExecutor"/> the in-process dispatcher uses, and publishes the answer back
/// to the role that asked.
/// </summary>
/// <remarks>
/// <para>
/// This is the loop a hosted service will drive (<c>WI-0092</c>), and it is deliberately a sequence rather than a
/// background service: nothing here starts a thread that outlives the caller. A test enumerates exactly as many turns as
/// it queued; a host decides when a role runs and on which worker. `WI-0092` stays its own item because hosted lifetime,
/// durable turn identity (<c>WI-0095</c>) and the rate budget (<c>WI-0091</c>) are three decisions this transport wave
/// does not take.
/// </para>
/// <para>
/// The pump is the proof that the bus does not bypass the engine: it has no model client and no tool surface of its own,
/// so a bus-delivered request crosses exactly the executor and its audit row that an in-process request does.
/// </para>
/// </remarks>
public sealed class AgentBusTurnPump
{
    private readonly IAgentMessageBus _bus;
    private readonly AgentTurnExecutor _executor;

    /// <summary>Creates the pump for one role at a time.</summary>
    /// <param name="bus">Transport the requests arrive over and the answers leave through.</param>
    /// <param name="executor">Executes one request as one turn.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public AgentBusTurnPump(IAgentMessageBus bus, AgentTurnExecutor executor)
    {
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(executor);

        _bus = bus;
        _executor = executor;
    }

    /// <summary>Runs every request queued for <paramref name="role"/>, publishing each answer to its sender.</summary>
    /// <param name="role">Role whose inbox this pump drains.</param>
    /// <param name="cancellationToken">Cancellation token; it stops the pump between turns.</param>
    /// <returns>One result per turn, in delivery order.</returns>
    public async IAsyncEnumerable<AgentTurnResult> RunAsync(
        PiqAgentRole role,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var envelope in _bus
                           .SubscribeAsync(role, Channels.AgentMessageKind.Request, cancellationToken)
                           .ConfigureAwait(false))
        {
            var result = await _executor.ExecuteAsync(envelope, cancellationToken).ConfigureAwait(false);

            if (result.Response is not null)
            {
                await _bus.PublishAsync(result.Response, cancellationToken).ConfigureAwait(false);
            }

            yield return result;
        }
    }
}
