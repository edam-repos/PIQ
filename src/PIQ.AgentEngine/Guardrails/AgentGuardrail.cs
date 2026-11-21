using PIQ.AgentEngine.Model;

namespace PIQ.AgentEngine.Guardrails;

/// <summary>
/// The rule the agent layer exists to keep, and the one function that recognises a name that would break it
/// (<c>WI-0032</c>, <code>AGENTS.md</code> §4).
/// </summary>
/// <remarks>
/// <para>
/// <b>The rule.</b> Analytics determine facts; AI explains meaning. An agent may describe a recorded number, never set
/// one, never alter a MOIF calculation and never place an order.
/// </para>
/// <para>
/// <b>Two locks, on purpose.</b> The first is structural: <see cref="IAgentReadTool"/> has no write member, so a tool
/// that could set a score cannot be written against the interface (<c>DEC-057</c>). The second is this recogniser: a
/// tool name that <em>states</em> a write — <c>OpportunityMetrics.Assess</c>, <c>Moif.Score.Set</c>,
/// <c>Orders.Place</c> — is refused before the toolbox is consulted, so a future engineer who registers a write tool
/// learns it from a failing test rather than from a score that moved in production. The registry would refuse it too;
/// the recogniser is what makes the reason say <em>why</em>.
/// </para>
/// <para>
/// <b>What it does not do.</b> It does not read the arguments, judge the prose or score the answer. A keyword check
/// over free text would be a guess dressed as a guardrail; the guard that no prose can pass is the missing write
/// surface itself.
/// </para>
/// </remarks>
public static class AgentGuardrail
{
    /// <summary>The rule every refusal quotes.</summary>
    public const string Rule = "Analytics determine facts; AI explains meaning.";

    /// <summary>
    /// Verbs that only a write can be spelled with. A tool name is split on non-alphanumeric characters and each part
    /// is compared as a whole word and as a prefix, so <c>Moif.Score.Set</c> is recognised while <c>ReadScorecard</c> is
    /// not.
    /// </summary>
    private static readonly string[] WriteVerbs =
    [
        "write",
        "set",
        "update",
        "delete",
        "remove",
        "create",
        "insert",
        "place",
        "execute",
        "submit",
        "persist",
        "save",
        "commit",
        "override",
        "mutate",
        "patch",
        "assess",
        "recalculate",
        "recompute",
        "migrate",
    ];

    /// <summary>Whether a tool name states a write and may therefore never run.</summary>
    /// <param name="toolName">Name the agent asked for.</param>
    /// <returns><c>true</c> when the name spells an operation that would produce a fact.</returns>
    public static bool IsWriteShaped(string? toolName)
    {
        if (string.IsNullOrWhiteSpace(toolName))
        {
            return false;
        }

        var parts = toolName.Split(
            [' ', '.', ':', '/', '\\', '-', '_', '|', '#', '(', ')', '[', ']', ',', '+', '=', '@', '$', '!', '?'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return parts.Any(part => WriteVerbs.Any(verb => part.StartsWith(verb, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>The refusal a write-shaped call receives, naming the rule and the operation it asked for.</summary>
    /// <param name="toolName">Name the agent asked for.</param>
    /// <returns>A sentence a log, a test and a person can all read.</returns>
    public static string WriteRefusal(string toolName) =>
        $"Refused: '{toolName}' asks for a write. {Rule} An agent may explain a recorded number; it may not set a score, alter a MOIF calculation, record an expectation or place an order.";

    /// <summary>
    /// The refusal an answer receives when it reports evidence without the fingerprint of the record it came from.
    /// </summary>
    /// <param name="toolName">Tool that answered without a fingerprint.</param>
    /// <returns>The refusal, which names the missing evidence rather than the tool's intent.</returns>
    public static string UngroundedRefusal(string toolName) =>
        $"Refused: '{toolName}' answered without the fingerprint of what it read. {Rule} An explanation that cannot be traced to a recorded fact is a claim, not an explanation.";

    /// <summary>
    /// Digests the evidence a tool read, so an answer's fingerprint is a function of the evidence and never of the
    /// moment it was read (<see cref="AgentFingerprint"/>).
    /// </summary>
    /// <param name="toolName">Tool that read the evidence.</param>
    /// <param name="evidence">Evidence lines the tool is reporting.</param>
    /// <returns>The fingerprint an <see cref="AgentToolResult"/> carries.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static string EvidenceFingerprint(string toolName, IReadOnlyList<string> evidence)
    {
        ArgumentNullException.ThrowIfNull(toolName);
        ArgumentNullException.ThrowIfNull(evidence);

        return AgentFingerprint.Digest($"agent-evidence|{toolName}|{string.Join(';', evidence)}");
    }
}
