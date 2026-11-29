namespace PIQ.Client.Shared;

/// <summary>
/// How much the diagnostics sink records (<c>WAVE-3.20</c>, <c>DEC-145</c>). The default is today's behaviour: failures
/// only. The level is a per-browser display preference — never a credential — and it filters <b>information</b> only:
/// warnings and errors are recorded at every level.
/// </summary>
public enum PiqTraceLevel
{
    /// <summary>Record failures only; the panel stays quiet (the default).</summary>
    Failures = 0,

    /// <summary>Record failures and one entry per successful API call.</summary>
    Workflow = 1,

    /// <summary>Record failures, workflow and the navigation and session-lifecycle lines.</summary>
    Verbose = 2,
}

/// <summary>
/// The three trace levels as the browser stores them and the settings modal names them (<c>DEC-145</c>).
/// <para>
/// The storage values are the contract with <c>wwwroot/js/piq-trace.js</c>: an absent, unknown or refused value reads
/// as <see cref="PiqTraceLevel.Failures"/>, because a display preference must never stop the client from loading.
/// </para>
/// </summary>
public static class PiqTraceLevels
{
    /// <summary>Stored value for failures only.</summary>
    public const string FailuresValue = "failures";

    /// <summary>Stored value for workflow.</summary>
    public const string WorkflowValue = "workflow";

    /// <summary>Stored value for verbose.</summary>
    public const string VerboseValue = "verbose";

    /// <summary>The level the settings modal offers, in the order it offers them.</summary>
    public static IReadOnlyList<PiqTraceLevel> All { get; } = new[]
    {
        PiqTraceLevel.Failures,
        PiqTraceLevel.Workflow,
        PiqTraceLevel.Verbose,
    };

    /// <summary>The exact label the settings modal shows for a level.</summary>
    /// <param name="level">Level to name.</param>
    /// <returns><c>Failures only</c>, <c>Workflow</c> or <c>Verbose</c>.</returns>
    public static string Label(PiqTraceLevel level) => level switch
    {
        PiqTraceLevel.Workflow => "Workflow",
        PiqTraceLevel.Verbose => "Verbose",
        _ => "Failures only",
    };

    /// <summary>The value <c>piq-trace</c> holds for a level.</summary>
    /// <param name="level">Level to store.</param>
    /// <returns><c>failures</c>, <c>workflow</c> or <c>verbose</c>.</returns>
    public static string ToStorageValue(PiqTraceLevel level) => level switch
    {
        PiqTraceLevel.Workflow => WorkflowValue,
        PiqTraceLevel.Verbose => VerboseValue,
        _ => FailuresValue,
    };

    /// <summary>
    /// Reads a stored value, treating anything this client did not write as failures. Never throws: a broken or absent
    /// preference is the quiet default, not a page that cannot load.
    /// </summary>
    /// <param name="stored">Value read from <c>piq-trace</c>.</param>
    /// <returns>The level the value names, or <see cref="PiqTraceLevel.Failures"/>.</returns>
    public static PiqTraceLevel Parse(string? stored) => stored?.Trim().ToLowerInvariant() switch
    {
        WorkflowValue => PiqTraceLevel.Workflow,
        VerboseValue => PiqTraceLevel.Verbose,
        _ => PiqTraceLevel.Failures,
    };
}
