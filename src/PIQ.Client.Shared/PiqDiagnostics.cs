using System.Globalization;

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
/// <param name="Message">What happened, in one line — the status and elapsed time for a call; its request line is separate.</param>
/// <param name="Detail">Optional detail: the problem document, the exception, the payload fragment.</param>
/// <param name="Request">
/// The whole request line an API call used — method, path and query string, query keys and values included — kept apart
/// from <paramref name="Message"/> so the panel can render it on its own row. It replaced the path-only route on
/// 2026-11-29 (<c>WAVE-3.23</c>, <c>DEC-149</c>): the lead asked to see the whole request, and a route carrying an
/// identifier is several times the width of the rest of the line. No credential travels in a URI.
/// </param>
/// <param name="ActivityId">The action this entry belongs to, when one was in progress (<c>DEC-147</c>); otherwise <c>null</c>.</param>
public sealed record PiqDiagnosticEntry(
    long Sequence,
    DateTimeOffset RecordedAtUtc,
    PiqDiagnosticSeverity Severity,
    string Source,
    string Message,
    string? Detail,
    string? Request = null,
    string? ActivityId = null);

/// <summary>
/// One user action's activity, as the panel reports it (<c>WAVE-3.22</c>, <c>DEC-147</c>): the reader's label for the
/// action, when it ran, and what it did. The counts are of what the sink recorded, so a group whose entries were later
/// evicted still tells the truth about the action.
/// </summary>
/// <param name="ActivityId">Identifier the entries were stamped with.</param>
/// <param name="Label">What the reader did, for example <c>Archive PIQX</c>.</param>
/// <param name="StartedAtUtc">When the scope opened.</param>
/// <param name="CompletedAtUtc">When it closed; <c>null</c> while the action is still running.</param>
/// <param name="EntryCount">How many entries the action recorded.</param>
/// <param name="IssueCount">How many of them were warnings or errors.</param>
public sealed record PiqDiagnosticActivity(
    string ActivityId,
    string Label,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    int EntryCount,
    int IssueCount)
{
    /// <summary>Whether the action finished.</summary>
    public bool IsComplete => CompletedAtUtc is not null;

    /// <summary>Whether anything the action did was refused or broke.</summary>
    public bool Failed => IssueCount > 0;

    /// <summary>How long the action took; still counting while it runs.</summary>
    public TimeSpan Duration => (CompletedAtUtc ?? StartedAtUtc) - StartedAtUtc;
}

/// <summary>
/// The scope of one user action (<c>WAVE-3.22</c>, <c>DEC-147</c>): while it is alive the sink stamps every entry with its
/// identifier, and disposing it closes the activity so the panel can report how the action went. A call site writes
/// <c>using var activity = Diagnostics.BeginActivity("Archive PIQX");</c> and nothing else.
/// </summary>
public sealed class PiqActivityScope : IDisposable
{
    private readonly PiqDiagnostics _sink;
    private bool _completed;

    internal PiqActivityScope(PiqDiagnostics sink, string activityId)
    {
        _sink = sink;
        ActivityId = activityId;
    }

    /// <summary>The identifier the entries of this action carry.</summary>
    public string ActivityId { get; }

    /// <summary>Closes the activity. Disposing twice closes it once, so a <c>using</c> inside a <c>finally</c> is safe.</summary>
    public void Dispose()
    {
        if (_completed)
        {
            return;
        }

        _completed = true;
        _sink.CompleteActivity(ActivityId);
    }
}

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
/// <para>
/// <c>WAVE-3.22</c> (<c>DEC-147</c>) adds activities: a user action opens a scope, its calls are stamped with it, and the
/// panel renders them as one block instead of a run of unrelated lines. The grouping is presentation only — the level's
/// rules, the counters and the bound are unchanged.
/// </para>
/// </summary>
public sealed class PiqDiagnostics
{
    /// <summary>How many entries are kept; the oldest is dropped when the sink is full.</summary>
    public const int Capacity = 200;

    /// <summary>How many activities are kept, so a long session cannot accumulate group headers without bound.</summary>
    public const int ActivityCapacity = 50;

    private readonly List<PiqDiagnosticEntry> _entries = new(Capacity);
    private readonly List<PiqDiagnosticActivity> _activities = new(ActivityCapacity);
    private readonly List<OpenActivity> _open = new();
    private long _sequence;
    private long _activitySequence;

    /// <summary>Raised after every report, every admitted change and every clear, so a panel repaints without polling.</summary>
    public event Action? Changed;

    /// <summary>The entries, newest first.</summary>
    public IReadOnlyList<PiqDiagnosticEntry> Entries => _entries;

    /// <summary>The activities, most recently closed first (<c>DEC-147</c>).</summary>
    public IReadOnlyList<PiqDiagnosticActivity> Activities => _activities;

    /// <summary>The action currently in progress, or <c>null</c> when none is open.</summary>
    public PiqDiagnosticActivity? CurrentActivity => _open.Count == 0 ? null : _open[^1].Snapshot();

    /// <summary>
    /// Opens an activity: every entry recorded until the scope is disposed is stamped with it, and the panel renders those
    /// entries as one block under the label (<c>WAVE-3.22</c>, <c>DEC-147</c>).
    /// </summary>
    /// <param name="label">What the reader did, for example <c>Archive PIQX</c>.</param>
    /// <returns>The scope; disposing it closes the activity.</returns>
    public PiqActivityScope BeginActivity(string label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);

        var activity = new OpenActivity(
            string.Create(CultureInfo.InvariantCulture, $"activity-{++_activitySequence}"),
            label.Trim(),
            DateTimeOffset.UtcNow);

        _open.Add(activity);
        Changed?.Invoke();

        return new PiqActivityScope(this, activity.ActivityId);
    }

    /// <summary>Finds a recorded activity by the identifier its entries carry, for the panel's grouping.</summary>
    /// <param name="activityId">Identifier stamped on the entries.</param>
    /// <returns>The activity, or <c>null</c> when it is not held (cleared, or evicted).</returns>
    public PiqDiagnosticActivity? FindActivity(string activityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(activityId);

        var open = _open.FindLast(activity => activity.ActivityId == activityId);

        return open is not null
            ? open.Snapshot()
            : _activities.Find(activity => activity.ActivityId == activityId);
    }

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
    /// recorded, and information is dropped rather than evicting an issue when the sink is full. An entry recorded while
    /// an activity is open is stamped with it (<c>DEC-147</c>).
    /// </summary>
    /// <param name="severity">How serious it is.</param>
    /// <param name="source">Where it came from.</param>
    /// <param name="message">What happened; a blank message is recorded as an unnamed issue rather than dropped.</param>
    /// <param name="detail">Optional detail for a reader investigating.</param>
    /// <param name="request">The whole request line, when the entry describes an API call: method, path and query.</param>
    /// <returns>The recorded entry, or <c>null</c> when the level or the bound did not admit it.</returns>
    public PiqDiagnosticEntry? Report(
        PiqDiagnosticSeverity severity,
        string source,
        string message,
        string? detail = null,
        string? request = null)
    {
        if (!Admits(severity))
        {
            return null;
        }

        var activity = _open.Count == 0 ? null : _open[^1];

        var entry = new PiqDiagnosticEntry(
            ++_sequence,
            DateTimeOffset.UtcNow,
            severity,
            string.IsNullOrWhiteSpace(source) ? "Client" : source,
            string.IsNullOrWhiteSpace(message) ? "An issue was reported without a message." : message,
            string.IsNullOrWhiteSpace(detail) ? null : detail,
            string.IsNullOrWhiteSpace(request) ? null : request,
            activity?.ActivityId);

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
        activity?.Record(severity);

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
    /// <param name="message">What happened, in one line: method, status and elapsed.</param>
    /// <param name="detail">Optional detail.</param>
    /// <param name="request">The call's whole request line, rendered on its own row (<c>DEC-149</c>).</param>
    /// <returns>The recorded entry, or <c>null</c>.</returns>
    public PiqDiagnosticEntry? Trace(string source, string message, string? detail = null, string? request = null) =>
        IsTracingWorkflow ? Report(PiqDiagnosticSeverity.Info, source, message, detail, request) : null;

    /// <summary>
    /// Records one lifecycle line — navigation or a session change — at <see cref="PiqTraceLevel.Verbose"/> only.
    /// </summary>
    /// <param name="source">Where the line came from, for example <c>Navigation</c> or <c>Session</c>.</param>
    /// <param name="message">What happened, in one line.</param>
    /// <param name="detail">Optional detail.</param>
    /// <param name="request">An optional request line, when the line describes one.</param>
    /// <returns>The recorded entry, or <c>null</c>.</returns>
    public PiqDiagnosticEntry? TraceVerbose(string source, string message, string? detail = null, string? request = null) =>
        IsTracingVerbose ? Report(PiqDiagnosticSeverity.Info, source, message, detail, request) : null;

    /// <summary>Drops everything the sink holds, activities included. The panel's "Clear" is this, and nothing else.</summary>
    public void Clear()
    {
        _entries.Clear();
        _activities.Clear();
        _open.Clear();
        ErrorCount = 0;
        WarningCount = 0;
        Changed?.Invoke();
    }

    /// <summary>
    /// Closes one activity: stamps its completion, records its counts and publishes the change. Called by
    /// <see cref="PiqActivityScope.Dispose"/>; an activity already closed or cleared is a no-op.
    /// </summary>
    /// <param name="activityId">Identifier the scope opened.</param>
    public void CompleteActivity(string activityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(activityId);

        var index = _open.FindLastIndex(activity => activity.ActivityId == activityId);
        if (index < 0)
        {
            return;
        }

        var activity = _open[index];
        _open.RemoveAt(index);

        _activities.Insert(0, activity.Complete(DateTimeOffset.UtcNow));

        while (_activities.Count > ActivityCapacity)
        {
            _activities.RemoveAt(_activities.Count - 1);
        }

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

    /// <summary>An activity that is still running: its counts move as the action records entries (<c>DEC-147</c>).</summary>
    private sealed class OpenActivity
    {
        private int _entryCount;
        private int _issueCount;

        public OpenActivity(string activityId, string label, DateTimeOffset startedAtUtc)
        {
            ActivityId = activityId;
            Label = label;
            StartedAtUtc = startedAtUtc;
        }

        public string ActivityId { get; }

        public string Label { get; }

        public DateTimeOffset StartedAtUtc { get; }

        /// <summary>Counts one entry the action recorded; an issue counts once, whatever its severity.</summary>
        /// <param name="severity">Severity of the entry.</param>
        public void Record(PiqDiagnosticSeverity severity)
        {
            _entryCount++;

            if (severity != PiqDiagnosticSeverity.Info)
            {
                _issueCount++;
            }
        }

        /// <summary>The running activity as the panel reads it.</summary>
        /// <returns>An incomplete activity record.</returns>
        public PiqDiagnosticActivity Snapshot() =>
            new(ActivityId, Label, StartedAtUtc, null, _entryCount, _issueCount);

        /// <summary>The activity as it stands when its scope closes.</summary>
        /// <param name="completedAtUtc">When the scope closed.</param>
        /// <returns>The completed activity record.</returns>
        public PiqDiagnosticActivity Complete(DateTimeOffset completedAtUtc) =>
            new(ActivityId, Label, StartedAtUtc, completedAtUtc, _entryCount, _issueCount);
    }
}
