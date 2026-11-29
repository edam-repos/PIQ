using System.Globalization;

namespace PIQ.Client.Shared;

/// <summary>
/// One block of the diagnostics panel (<c>WAVE-3.22</c>, <c>DEC-147</c>): a user action and the entries recorded during it,
/// or a run of entries recorded outside any action (<see cref="Activity"/> is <c>null</c>). The panel renders these blocks
/// and <see cref="PiqDiagnosticsText"/> copies them, so what is pasted is what was read.
/// </summary>
/// <param name="Activity">The action, or <c>null</c> when the block holds ungrouped entries.</param>
/// <param name="Entries">The block's entries, newest first.</param>
public sealed record PiqDiagnosticBlock(
    PiqDiagnosticActivity? Activity,
    IReadOnlyList<PiqDiagnosticEntry> Entries);

/// <summary>
/// The one owner of the text the diagnostics panel copies (<c>WAVE-3.22</c> refinement, <c>DEC-148</c>): a single entry, one
/// action's group, or the whole document as the panel shows it. The Copy all button and a group's Copy button both go
/// through here, so the clipboard cannot describe entries differently from the panel — and nothing but the panel's own
/// text is ever copied (no credential, no body, no header; the request line is the whole request, query included,
/// <c>DEC-149</c>).
/// </summary>
public static class PiqDiagnosticsText
{
    /// <summary>Groups the entries the way the panel shows them, newest first.</summary>
    /// <param name="entries">The sink's entries, newest first.</param>
    /// <param name="findActivity">Looks an activity up by the identifier its entries carry.</param>
    /// <returns>Consecutive entries carrying the same activity as one block; an ungrouped run as one block.</returns>
    public static IReadOnlyList<PiqDiagnosticBlock> Blocks(
        IReadOnlyList<PiqDiagnosticEntry> entries,
        Func<string, PiqDiagnosticActivity?> findActivity)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(findActivity);

        var blocks = new List<PiqDiagnosticBlock>();
        var current = new List<PiqDiagnosticEntry>();
        string? activityId = null;

        void Flush()
        {
            if (current.Count == 0)
            {
                return;
            }

            blocks.Add(new PiqDiagnosticBlock(
                activityId is null ? null : findActivity(activityId),
                current.ToArray()));

            current.Clear();
        }

        foreach (var entry in entries)
        {
            if (entry.ActivityId != activityId)
            {
                Flush();
                activityId = entry.ActivityId;
            }

            current.Add(entry);
        }

        Flush();

        return blocks;
    }

    /// <summary>
    /// What a group's header says about its action: how many calls it made, how long it took and whether anything failed.
    /// The panel renders this and the copy prints it, so the two cannot disagree.
    /// </summary>
    /// <param name="activity">The action to describe.</param>
    /// <returns>One line, for example <c>2 calls · 33 ms · no issues</c>.</returns>
    public static string Meta(PiqDiagnosticActivity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);

        var calls = string.Create(
            CultureInfo.InvariantCulture,
            $"{activity.EntryCount} call{(activity.EntryCount == 1 ? string.Empty : "s")}");

        var elapsed = string.Create(
            CultureInfo.InvariantCulture,
            $"{Math.Round(activity.Duration.TotalMilliseconds)} ms");

        var issues = activity.IssueCount switch
        {
            0 => "no issues",
            1 => "1 issue",
            var count => string.Create(CultureInfo.InvariantCulture, $"{count} issues"),
        };

        var running = activity.IsComplete ? string.Empty : " · running";

        return $"{calls} · {elapsed}{running} · {issues}";
    }

    /// <summary>
    /// One entry as text: the line the panel shows, then its whole request line when it names one, then its detail.
    /// </summary>
    /// <param name="entry">The entry to render.</param>
    /// <returns>The entry's text.</returns>
    public static string Entry(PiqDiagnosticEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var text = string.Create(
            CultureInfo.InvariantCulture,
            $"{entry.RecordedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss} [{entry.Severity}] {entry.Source}: {entry.Message}");

        if (entry.Request is { Length: > 0 } request)
        {
            text += Environment.NewLine + "    " + request;
        }

        if (entry.Detail is { Length: > 0 } detail)
        {
            text += Environment.NewLine + detail;
        }

        return text;
    }

    /// <summary>
    /// One group as text: the header line and that action's entries — and nothing else, so copying a group cannot carry a
    /// neighbouring action's evidence (<c>DEC-148</c> point 2).
    /// </summary>
    /// <param name="block">The block to render.</param>
    /// <returns>The group's text, or the plain entries when the block is not an action.</returns>
    public static string Group(PiqDiagnosticBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);

        var lines = new List<string>();

        if (block.Activity is { } activity)
        {
            lines.Add($"{activity.Label} · {Meta(activity)}");
        }

        lines.AddRange(block.Entries.Select(Entry));

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// The whole panel as text, in the order it is shown: a header and its entries for each action, a plain line for
    /// anything recorded outside one (<c>DEC-148</c> point 3).
    /// </summary>
    /// <param name="blocks">The blocks the panel renders, newest first.</param>
    /// <returns>The document, one blank line between blocks.</returns>
    public static string All(IReadOnlyList<PiqDiagnosticBlock> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);

        return string.Join(
            Environment.NewLine + Environment.NewLine,
            blocks.Select(Group));
    }
}
