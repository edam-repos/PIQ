using System.Globalization;

namespace PIQ.AgentEngine.Model;

/// <summary>
/// What a model answered: the explanation itself and the identifier of whatever produced it.
/// </summary>
/// <remarks>
/// The answer is prose. PIQ never parses a number out of it — an explanation that is also a source of numbers would
/// be the guardrail's first hole (WI-0032) — so this record carries no parsed fields to tempt a caller.
/// </remarks>
public sealed record AgentModelResponse
{
    /// <summary>The explanation, as written.</summary>
    public required string Text { get; init; }

    /// <summary>
    /// Identifier of the thing that answered — a stub name today, a provider model identifier once a runtime is
    /// approved (<c>DEC-046</c>). Recorded on every audit row so an explanation can always be traced to its author.
    /// </summary>
    public required string ModelId { get; init; }

    /// <summary>Digest of the answer, hashed with the model identifier and never with the clock.</summary>
    public string Fingerprint => AgentFingerprint.Digest(
        string.Create(CultureInfo.InvariantCulture, $"agent-model-response|{ModelId}|{Text}"));
}
