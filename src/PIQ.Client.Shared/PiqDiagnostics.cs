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
/// </summary>
public sealed class PiqDiagnostics
{
    /// <summary>How many entries are kept; the oldest is dropped when the sink is full.</summary>
    public const int Capacity = 200;

    private readonly List<PiqDiagnosticEntry> _entries = new(Capacity);
    private long _sequence;

    /// <summary>Raised after every report and every clear, so a panel can repaint without polling.</summary>
    public event Action? Changed;

    /// <summary>The entries, newest first.</summary>
    public IReadOnlyList<PiqDiagnosticEntry> Entries => _entries;

    /// <summary>How many errors the sink currently holds.</summary>
    public int ErrorCount { get; private set; }

    /// <summary>How many warnings the sink currently holds.</summary>
    public int WarningCount { get; private set; }

    /// <summary>Whether anything worth a reader's attention is held.</summary>
    public bool HasIssues => ErrorCount > 0 || WarningCount > 0;

    /// <summary>Records one diagnostic message and publishes it.</summary>
    /// <param name="severity">How serious it is.</param>
    /// <param name="source">Where it came from.</param>
    /// <param name="message">What happened; a blank message is recorded as an unnamed issue rather than dropped.</param>
    /// <param name="detail">Optional detail for a reader investigating.</param>
    /// <returns>The entry that was recorded.</returns>
    public PiqDiagnosticEntry Report(
        PiqDiagnosticSeverity severity,
        string source,
        string message,
        string? detail = null)
    {
        var entry = new PiqDiagnosticEntry(
            ++_sequence,
            DateTimeOffset.UtcNow,
            severity,
            string.IsNullOrWhiteSpace(source) ? "Client" : source,
            string.IsNullOrWhiteSpace(message) ? "An issue was reported without a message." : message,
            string.IsNullOrWhiteSpace(detail) ? null : detail);

        _entries.Insert(0, entry);

        if (severity == PiqDiagnosticSeverity.Error)
        {
            ErrorCount++;
        }
        else if (severity == PiqDiagnosticSeverity.Warning)
        {
            WarningCount++;
        }

        if (_entries.Count > Capacity)
        {
            var dropped = _entries[^1];
            _entries.RemoveAt(_entries.Count - 1);

            if (dropped.Severity == PiqDiagnosticSeverity.Error)
            {
                ErrorCount--;
            }
            else if (dropped.Severity == PiqDiagnosticSeverity.Warning)
            {
                WarningCount--;
            }
        }

        Changed?.Invoke();
        return entry;
    }

    /// <summary>Drops everything the sink holds. The panel's "Clear" is this, and nothing else.</summary>
    public void Clear()
    {
        _entries.Clear();
        ErrorCount = 0;
        WarningCount = 0;
        Changed?.Invoke();
    }
}
