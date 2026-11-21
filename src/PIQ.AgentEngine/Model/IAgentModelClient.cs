namespace PIQ.AgentEngine.Model;

/// <summary>
/// The provider-agnostic seam every agent turn is answered through (<c>DEC-046</c>, <c>WI-0030</c>).
/// </summary>
/// <remarks>
/// <para>
/// Nothing in PIQ depends on which model answers: the guardrail (<c>WI-0032</c>) and the role contracts
/// (<c>WI-0031</c>) are about the <em>shape</em> of what an agent may do, and that shape is decided here, above the
/// provider. A real runtime is an adapter over this interface plus one configuration key — no consumer changes.
/// </para>
/// <para>
/// No implementation shipped in this repository talks to a network. That is deliberate: a suite that needs a live
/// model is a suite nobody runs, and the dependency itself is a procurement decision that has not been made
/// (<c>DEC-046</c>).
/// </para>
/// </remarks>
public interface IAgentModelClient
{
    /// <summary>Identifier the client reports on every answer it produces.</summary>
    string ModelId { get; }

    /// <summary>Answers one turn.</summary>
    /// <param name="request">The ask: role, instruction, evidence fingerprint and boundary conditions.</param>
    /// <param name="cancellationToken">Cancellation token; a cancelled turn is recorded, not retried.</param>
    /// <returns>The explanation and the model identifier that produced it.</returns>
    ValueTask<AgentModelResponse> CompleteAsync(
        AgentModelRequest request,
        CancellationToken cancellationToken = default);
}
