namespace PIQ.Client.Shared;

/// <summary>How serious a diagnostic message is (<c>WAVE-3.10</c>).</summary>
public enum PiqDiagnosticSeverity
{
    /// <summary>A fact worth recording that is not a problem.</summary>
    Info,

    /// <summary>Something the client could not do, where the platform answered and the answer was a refusal.</summary>
    Warning,

    /// <summary>Something broke: a call that never arrived, or an answer this client could not read.</summary>
    Error,
}

/// <summary>
/// One diagnostic message the client recorded: when it happened, how serious it is, what produced it and what happened.
/// The detail carries the exception text or the problem document so a reader can paste it into a report — which is what
/// the panel's copy action copies.
/// </summary>
/// <param name="Sequence">Monotonic identifier, so the panel can tell "a new error" from a re-render.</param>
/// <param name="RecordedAtUtc">When the client recorded it.</param>
/// <param name="Severity">How serious it is.</param>
/// <param name="Source">Where it came from, for example <c>API</c> or <c>Browser</c>.</param>
/// <param name="Message">What happened, in one line.</param>
/// <param name="Detail">Optional detail: the problem document, the exception, the payload fragment.</param>
public sealed record PiqDiagnosticEntry(
    long Sequence,
    DateTimeOffset RecordedAtUtc,
    PiqDiagnosticSeverity Severity,
    string Source,
    string Message,
    string? Detail);

/// <summary>
/// The client's one diagnostics sink (<c>WAVE-3.10</c>, <c>DEC-129</c>): every failure the client can see is reported
/// here, the panel reads it, and nothing else has to know how it is displayed.
/// <para>
/// It is bounded on purpose — a failed poll must not become a memory leak — and it counts issues separately from
/// information so the panel can stay collapsed until something is wrong. It holds no credential and no payload: the
/// message and an optional detail string, nothing more.
/// </para>
/// <para>
/// <c>WAVE-3.20</c> (<c>DEC-145</c>) adds an opt-in trace level. The sink records only what the level admits, failures
/// at every level, and information never displaces an issue: when the 200-entry bound is reached an Info entry is the
/// first eviction candidate, and an Info entry that finds no Info to displace is dropped rather than evicting a failure.
/// </para>
/// </summary>
public sealed class PiqDiagnostics
{
    /// <summary>How many entries are kept; the oldest is dropped when the sink is full.</summary>
    public const int Capacity = 200;

    private readonly List<PiqDiagnosticEntry> _entries = new(Capacity);
    private long _sequence;

    /// <summary>Raised after every report, every admitted change and every clear, so a panel repaints without polling.</summary>
    public event Action? Changed;

    /// <summary>The entries, newest first.</summary>
    public IReadOnlyList<PiqDiagnosticEntry> Entries => _entries;

    /// <summary>How many errors the sink currently holds.</summary>
    public int ErrorCount { get; private set; }

    /// <summary>How many warnings the sink currently holds.</summary>
    public int WarningCount { get; private set; }

    /// <summary>Whether anything worth a reader's attention is held.</summary>
    public bool HasIssues => ErrorCount > 0 || WarningCount > 0;

    /// <summary>How much this sink records; failures only until a stored preference says otherwise (<c>DEC-145</c>).</summary>
    public PiqTraceLevel TraceLevel { get; private set; } = PiqTraceLevel.Failures;

    /// <summary>Whether workflow information (one entry per successful API call) is being recorded.</summary>
    public bool IsTracingWorkflow => TraceLevel >= PiqTraceLevel.Workflow;

    /// <summary>Whether the navigation and session-lifecycle lines are being recorded.</summary>
    public bool IsTracingVerbose => TraceLevel == PiqTraceLevel.Verbose;

    /// <summary>
    /// Applies a trace level. Publishes <see cref="Changed"/> once when the value actually moves, so a panel shows the
    /// new level without a reload; a no-op level publishes nothing.
    /// </summary>
    /// <param name="level">Level to apply.</param>
    /// <returns><c>true</c> when the level changed.</returns>
    public bool SetTraceLevel(PiqTraceLevel level)
    {
        if (TraceLevel == level)
        {
            return false;
        }

        TraceLevel = level;
        Changed?.Invoke();
        return true;
    }

    /// <summary>
    /// Whether the level admits an entry of this severity. Information is admitted at Workflow and Verbose only;
    /// warnings and errors are admitted at every level (<c>DEC-145</c>).
    /// </summary>
    /// <param name="severity">Severity of the candidate entry.</param>
    /// <returns><c>true</c> when the level records it.</returns>
    public bool Admits(PiqDiagnosticSeverity severity) =>
        severity != PiqDiagnosticSeverity.Info || TraceLevel != PiqTraceLevel.Failures;

    /// <summary>
    /// Records one diagnostic message the level admits and publishes it. A message the level does not admit is not
    /// recorded, and information is dropped rather than evicting an issue when the sink is full.
    /// </summary>
    /// <param name="severity">How serious it is.</param>
    /// <param name="source">Where it came from.</param>
    /// <param name="message">What happened; a blank message is recorded as an unnamed issue rather than dropped.</param>
    /// <param name="detail">Optional detail for a reader investigating.</param>
    /// <returns>The recorded entry, or <c>null</c> when the level or the bound did not admit it.</returns>
    public PiqDiagnosticEntry? Report(
        PiqDiagnosticSeverity severity,
        string source,
        string message,
        string? detail = null)
    {
        if (!Admits(severity))
        {
            return null;
        }

        var entry = new PiqDiagnosticEntry(
            ++_sequence,
            DateTimeOffset.UtcNow,
            severity,
            string.IsNullOrWhiteSpace(source) ? "Client" : source,
            string.IsNullOrWhiteSpace(message) ? "An issue was reported without a message." : message,
            string.IsNullOrWhiteSpace(detail) ? null : detail);

        if (_entries.Count >= Capacity)
        {
            var eviction = EvictionIndex(severity);

            // No room for information: the issue it would have displaced is worth more than the line.
            if (eviction < 0)
            {
                return null;
            }

            Drop(eviction);
        }

        _entries.Insert(0, entry);

        if (severity == PiqDiagnosticSeverity.Error)
        {
            ErrorCount++;
        }
        else if (severity == PiqDiagnosticSeverity.Warning)
        {
            WarningCount++;
        }

        Changed?.Invoke();
        return entry;
    }

    /// <summary>
    /// Records one workflow line — an API call that succeeded — when the level admits information. It is a no-op at
    /// Failures, so a call site can trace unconditionally.
    /// </summary>
    /// <param name="source">Where the line came from, for example <c>API</c>.</param>
    /// <param name="message">What happened, in one line.</param>
    /// <param name="detail">Optional detail.</param>
    /// <returns>The recorded entry, or <c>null</c>.</returns>
    public PiqDiagnosticEntry? Trace(string source, string message, string? detail = null) =>
        IsTracingWorkflow ? Report(PiqDiagnosticSeverity.Info, source, message, detail) : null;

    /// <summary>
    /// Records one lifecycle line — navigation or a session change — at <see cref="PiqTraceLevel.Verbose"/> only.
    /// </summary>
    /// <param name="source">Where the line came from, for example <c>Navigation</c> or <c>Session</c>.</param>
    /// <param name="message">What happened, in one line.</param>
    /// <param name="detail">Optional detail.</param>
    /// <returns>The recorded entry, or <c>null</c>.</returns>
    public PiqDiagnosticEntry? TraceVerbose(string source, string message, string? detail = null) =>
        IsTracingVerbose ? Report(PiqDiagnosticSeverity.Info, source, message, detail) : null;

    /// <summary>Drops everything the sink holds. The panel's "Clear" is this, and nothing else.</summary>
    public void Clear()
    {
        _entries.Clear();
        ErrorCount = 0;
        WarningCount = 0;
        Changed?.Invoke();
    }

    /// <summary>
    /// The oldest entry that may be displaced. Information displaces the oldest information; an issue displaces the
    /// oldest information first and the oldest entry otherwise. Returns <c>-1</c> when an Info entry has no room.
    /// </summary>
    private int EvictionIndex(PiqDiagnosticSeverity incoming)
    {
        for (var index = _entries.Count - 1; index >= 0; index--)
        {
            if (_entries[index].Severity == PiqDiagnosticSeverity.Info)
            {
                return index;
            }
        }

        return incoming == PiqDiagnosticSeverity.Info ? -1 : _entries.Count - 1;
    }

    private void Drop(int index)
    {
        var dropped = _entries[index];
        _entries.RemoveAt(index);

        if (dropped.Severity == PiqDiagnosticSeverity.Error)
        {
            ErrorCount--;
        }
        else if (dropped.Severity == PiqDiagnosticSeverity.Warning)
        {
            WarningCount--;
        }
    }
}
