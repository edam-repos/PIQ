using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the copied text (<c>WAVE-3.22</c> refinement, <c>DEC-148</c>) without a browser: one group's copy carries its
/// header and only its own entries, the document walks the blocks in the order the panel shows them, an ungrouped entry is
/// a plain line, and an entry's route is its own line beneath the message.
/// </summary>
public sealed class PiqDiagnosticsTextTests
{
    private static readonly DateTimeOffset Recorded = new(2026, 11, 29, 20, 48, 12, TimeSpan.Zero);

    [Fact]
    public void OneGroupCopiesItsHeaderAndItsOwnEntriesOnly()
    {
        var archive = Activity("activity-1", "Archive PIQX", calls: 2, issues: 0);
        var restore = Activity("activity-2", "Restore PIQX", calls: 1, issues: 0);

        var entries = new[]
        {
            Entry("answered 200 in 41 ms", "activity-2", "POST /api/opportunities/x/restore", sequence: 3),
            Entry("answered 200 in 12 ms", "activity-1", "GET /api/opportunities?skip=0&take=50", sequence: 2),
            Entry("answered 200 in 41 ms", "activity-1", "POST /api/opportunities/x/archive", sequence: 1),
        };

        var blocks = PiqDiagnosticsText.Blocks(entries, id => Find(archive, restore, id));
        var archiveBlock = Assert.Single(blocks, block => block.Activity?.ActivityId == "activity-1");

        var text = PiqDiagnosticsText.Group(archiveBlock);

        Assert.StartsWith("Archive PIQX · ", text, StringComparison.Ordinal);
        Assert.Contains("2 calls", text, StringComparison.Ordinal);
        Assert.Contains("/api/opportunities/x/archive", text, StringComparison.Ordinal);
        Assert.Contains("answered 200 in 12 ms", text, StringComparison.Ordinal);

        // The neighbouring action never travels with it, and neither does its route.
        Assert.DoesNotContain("Restore PIQX", text, StringComparison.Ordinal);
        Assert.DoesNotContain("/restore", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDocumentWalksTheBlocksInTheOrderThePanelShowsThem()
    {
        var archive = Activity("activity-1", "Archive PIQX", calls: 1, issues: 0);
        var restore = Activity("activity-2", "Restore PIQX", calls: 1, issues: 0);

        var entries = new[]
        {
            Entry("answered 200 in 20 ms", "activity-2", "POST /api/opportunities/x/restore", sequence: 2),
            Entry("answered 200 in 41 ms", "activity-1", "POST /api/opportunities/x/archive", sequence: 1),
        };

        var text = PiqDiagnosticsText.All(PiqDiagnosticsText.Blocks(entries, id => Find(archive, restore, id)));

        // Newest first, as the panel renders it, with a blank line between blocks.
        Assert.True(
            text.IndexOf("Restore PIQX", StringComparison.Ordinal) < text.IndexOf("Archive PIQX", StringComparison.Ordinal),
            "The newest action must come first, as it does in the panel.");

        var blocks = text.Split(Environment.NewLine + Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, blocks.Length);
        Assert.Contains("Restore PIQX · ", blocks[0], StringComparison.Ordinal);
        Assert.Contains("Archive PIQX · ", blocks[1], StringComparison.Ordinal);
    }

    [Fact]
    public void AnUngroupedEntryIsCopiedAsAPlainLineWithoutAHeader()
    {
        var entries = new[]
        {
            Entry("answered 200 in 9 ms", activityId: null, request: "GET /api/security/me", sequence: 1),
        };

        var block = Assert.Single(PiqDiagnosticsText.Blocks(entries, _ => null));

        Assert.Null(block.Activity);
        Assert.Equal(PiqDiagnosticsText.Entry(entries[0]), PiqDiagnosticsText.Group(block));

        // No header line means the first line is the entry itself, and the route still has its own row beneath it.
        var lines = PiqDiagnosticsText.Group(block).Split(Environment.NewLine);
        Assert.DoesNotContain(" · ", lines[0], StringComparison.Ordinal);
        Assert.Equal("    GET /api/security/me", lines[1]);
    }

    [Fact]
    public void AnEntryPutsItsWholeRequestLineOnItsOwnRowAndKeepsItsDetail()
    {
        var entry = Entry("answered 403 in 12 ms", request: "POST /api/opportunities/x/archive", detail: "Forbidden: the capability is missing.");

        var lines = PiqDiagnosticsText.Entry(entry).Split(Environment.NewLine);

        Assert.Equal(3, lines.Length);
        Assert.Contains("[Info] API: answered 403 in 12 ms", lines[0], StringComparison.Ordinal);
        Assert.DoesNotContain("/api/", lines[0], StringComparison.Ordinal);
        Assert.Equal("    POST /api/opportunities/x/archive", lines[1]);
        Assert.Equal("Forbidden: the capability is missing.", lines[2]);
    }

    [Fact]
    public void TheMetaCountsCallsAndSaysWhetherTheActionFailedOrIsRunning()
    {
        var running = new PiqDiagnosticActivity("activity-1", "Archive PIQX", Recorded, null, EntryCount: 2, IssueCount: 0);
        var failed = new PiqDiagnosticActivity(
            "activity-2",
            "Archive PIQX",
            Recorded,
            Recorded.AddMilliseconds(33),
            EntryCount: 2,
            IssueCount: 1);

        Assert.Contains("2 calls", PiqDiagnosticsText.Meta(running), StringComparison.Ordinal);
        Assert.Contains("running", PiqDiagnosticsText.Meta(running), StringComparison.Ordinal);
        Assert.Contains("no issues", PiqDiagnosticsText.Meta(running), StringComparison.Ordinal);

        Assert.DoesNotContain("running", PiqDiagnosticsText.Meta(failed), StringComparison.Ordinal);
        Assert.Contains("1 issue", PiqDiagnosticsText.Meta(failed), StringComparison.Ordinal);
        Assert.Contains("33 ms", PiqDiagnosticsText.Meta(failed), StringComparison.Ordinal);
    }

    [Fact]
    public void BlocksSplitWhenTheActionChangesAndKeepEachRunTogether()
    {
        var one = Activity("activity-1", "Archive PIQX", calls: 2, issues: 0);

        var entries = new[]
        {
            Entry("answered 200 in 20 ms", "activity-1", sequence: 5),
            Entry("answered 200 in 20 ms", "activity-1", sequence: 4),
            Entry("Opened /", activityId: null, sequence: 3),
            Entry("Restored the stored session", activityId: null, sequence: 2),
            Entry("answered 200 in 20 ms", "activity-1", sequence: 1),
        };

        var blocks = PiqDiagnosticsText.Blocks(entries, id => Find(one, id));

        Assert.Equal(3, blocks.Count);
        Assert.Equal("activity-1", blocks[0].Activity?.ActivityId);
        Assert.Equal(2, blocks[0].Entries.Count);
        Assert.Null(blocks[1].Activity);
        Assert.Equal(2, blocks[1].Entries.Count);
        Assert.Equal("activity-1", blocks[2].Activity?.ActivityId);
        Assert.Single(blocks[2].Entries);
    }

    private static PiqDiagnosticEntry Entry(
        string message,
        string? activityId = null,
        string? request = null,
        string? detail = null,
        int sequence = 1) =>
        new(
            sequence,
            Recorded,
            PiqDiagnosticSeverity.Info,
            "API",
            message,
            detail,
            request,
            activityId);

    private static PiqDiagnosticActivity Activity(string id, string label, int calls, int issues) =>
        new(id, label, Recorded, Recorded.AddMilliseconds(33), calls, issues);

    private static PiqDiagnosticActivity? Find(
        PiqDiagnosticActivity first,
        PiqDiagnosticActivity second,
        string activityId) =>
        new[] { first, second }.FirstOrDefault(activity => activity.ActivityId == activityId);

    private static PiqDiagnosticActivity? Find(PiqDiagnosticActivity activity, string activityId) =>
        activity.ActivityId == activityId ? activity : null;
}
