using System.Globalization;

namespace PIQ.AgentEngine.Model;

/// <summary>
/// The default answerer: a deterministic stub that proves the seam is wired without a network call, a package or a
/// key (<c>DEC-046</c>, <c>WI-0030</c>).
/// </summary>
/// <remarks>
/// <para>
/// The stub composes its answer from the request's own fingerprint, so the same ask always produces the same text and
/// a different ask produces a different one. That is what makes it usable as the pin for routing, auditing and the
/// guardrail tests: a test asserting "an explanation came back for this evidence" cannot silently start depending on
/// a model's mood.
/// </para>
/// <para>
/// The text says what it is. A stub that answered as though it had read the evidence would be a fabrication the
/// platform ships, which is what the guardrail exists to prevent — so it names the evidence it did not read and the
/// fact that it set nothing.
/// </para>
/// </remarks>
public sealed class DeterministicAgentModelClient : IAgentModelClient
{
    /// <summary>Identifier reported on every answer; also the value of <c>PIQ:Agents:ModelClient</c> today.</summary>
    public const string Identifier = "piq-deterministic-stub";

    /// <summary>Characters of a fingerprint a human reads in the stub's text.</summary>
    private const int FingerprintPreviewLength = 12;

    /// <inheritdoc />
    public string ModelId => Identifier;

    /// <inheritdoc />
    public ValueTask<AgentModelResponse> CompleteAsync(
        AgentModelRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var evidence = string.IsNullOrWhiteSpace(request.EvidenceFingerprint)
            ? "no recorded evidence named"
            : string.Create(
                CultureInfo.InvariantCulture,
                $"evidence {AgentFingerprint.Shorten(request.EvidenceFingerprint, FingerprintPreviewLength)}");

        var text = string.Create(
            CultureInfo.InvariantCulture,
            $"[{Identifier}] {request.Role} turn over {evidence}; request {AgentFingerprint.Shorten(request.Fingerprint, FingerprintPreviewLength)}. This is a deterministic placeholder: it reads no evidence, sets no number and calls no model.");

        return ValueTask.FromResult(new AgentModelResponse { Text = text, ModelId = Identifier });
    }
}
