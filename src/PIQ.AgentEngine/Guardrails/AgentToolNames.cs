namespace PIQ.AgentEngine.Guardrails;

/// <summary>
/// The names of the tools an agent may call (<c>WI-0031</c>). Constants rather than literals because a role contract, a
/// registry entry and a test all have to mean the same string.
/// </summary>
public static class AgentToolNames
{
    /// <summary>Reads the thesis behind an opportunity with its latest recorded health assessment.</summary>
    public const string ReadThesis = "read-thesis";

    /// <summary>Reads the latest recorded composite assessment and its evidence fingerprint.</summary>
    public const string ReadMetrics = "read-metrics";

    /// <summary>Reads the recorded event recalibrations of an opportunity.</summary>
    public const string ReadEvents = "read-events";

    /// <summary>Reads the recorded return attributions of an opportunity.</summary>
    public const string ReadAttribution = "read-attribution";

    /// <summary>Searches the knowledge projection for recorded documents.</summary>
    public const string ReadMemory = "read-memory";

    /// <summary>Every tool the platform exposes to an agent.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        ReadThesis,
        ReadMetrics,
        ReadEvents,
        ReadAttribution,
        ReadMemory,
    ];
}
