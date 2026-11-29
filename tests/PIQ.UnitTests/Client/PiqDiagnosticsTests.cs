using System.Text.Json;
using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the diagnostics sink (<c>WAVE-3.10</c>, <c>DEC-129</c>) and the trace level it gained in <c>WAVE-3.20</c>
/// (<c>DEC-145</c>): failures are recorded at every level, information only at Workflow and Verbose, the bound is one
/// 200-entry capacity, and information is never allowed to evict a failure. It also keeps the detail binding the lead's
/// click exposed: the opportunity payload carries an <c>industry</c> object beside its <c>summary</c>, and reading it as
/// a summary was a deserialization error rather than a page.
/// </summary>
public sealed class PiqDiagnosticsTests
{
    private const string DetailPayload = """
    {
      "summary": {
        "opportunityId": "6f0f6d3c-3f5a-4d1e-9d6a-2a7f0f0f0f01",
        "symbol": "SMOKE-ZZ",
        "companyName": "PIQ deployment check fixture",
        "exchange": "NASDAQ",
        "sector": "Technology",
        "industry": "Software",
        "isActive": true,
        "thesis": null
      },
      "company": { "businessDescription": "" },
      "industry": { "sector": "Technology", "industry": "Software" },
      "metrics": { "opportunityScore": 0 },
      "market": null,
      "recentFinancials": []
    }
    """;

    [Fact]
    public void TheDetailPayloadBindsItsSummaryAndIgnoresTheBlocksTheClientDoesNotRender()
    {
        var detail = JsonSerializer.Deserialize<OpportunityDetail>(DetailPayload, PiqClientJson.Options);

        Assert.NotNull(detail);
        Assert.Equal("SMOKE-ZZ", detail.Summary.Symbol);
        Assert.Equal("Software", detail.Summary.Industry);
        Assert.Equal("Technology", detail.Summary.Sector);
    }

    [Fact]
    public void ReadingTheDetailAsASummaryIsTheErrorTheLeadSaw()
    {
        // The bug the click exposed: the root's `industry` is an object, so binding the detail payload as a summary fails
        // on that path. Reading the envelope is the fix, and this fact keeps the failure mode named.
        Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<OpportunitySummary>(DetailPayload, PiqClientJson.Options));
    }

    [Fact]
    public void TheSinkKeepsNewestFirstAndCountsWhatWentWrong()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);
        var changes = 0;
        diagnostics.Changed += () => changes++;

        diagnostics.Report(PiqDiagnosticSeverity.Info, "Client", "loaded");
        diagnostics.Report(PiqDiagnosticSeverity.Warning, "API", "GET /x answered 404", "Not found");
        diagnostics.Report(PiqDiagnosticSeverity.Error, "API", "GET /y could not be reached");

        Assert.Equal(3, diagnostics.Entries.Count);
        Assert.Equal(3, changes);
        Assert.Equal("GET /y could not be reached", diagnostics.Entries[0].Message);
        Assert.Equal(1, diagnostics.ErrorCount);
        Assert.Equal(1, diagnostics.WarningCount);
        Assert.True(diagnostics.HasIssues);
        Assert.Null(diagnostics.Entries[0].Detail);
        Assert.Equal("Not found", diagnostics.Entries[1].Detail);

        // Information is held but is not an issue (DEC-145).
        Assert.Equal(PiqDiagnosticSeverity.Info, diagnostics.Entries[2].Severity);
    }

    [Fact]
    public void TheDefaultIsFailuresOnlySoInformationIsNotRecordedAtAll()
    {
        var diagnostics = new PiqDiagnostics();
        var changes = 0;
        diagnostics.Changed += () => changes++;

        Assert.Equal(PiqTraceLevel.Failures, diagnostics.TraceLevel);

        var information = diagnostics.Report(PiqDiagnosticSeverity.Info, "Client", "loaded");

        Assert.Null(information);
        Assert.Empty(diagnostics.Entries);
        Assert.Equal(0, changes);
        Assert.False(diagnostics.HasIssues);

        // A failure is admitted at the default, so the quiet level is a filter, not a mute.
        Assert.NotNull(diagnostics.Report(PiqDiagnosticSeverity.Warning, "API", "GET /x answered 404"));
        Assert.Single(diagnostics.Entries);
        Assert.True(diagnostics.HasIssues);
    }

    [Fact]
    public void TheSinkIsBoundedAndItsCountersFollowWhatItDrops()
    {
        var diagnostics = new PiqDiagnostics();

        for (var index = 0; index < PiqDiagnostics.Capacity + 5; index++)
        {
            diagnostics.Report(PiqDiagnosticSeverity.Error, "API", $"failure {index}");
        }

        Assert.Equal(PiqDiagnostics.Capacity, diagnostics.Entries.Count);
        Assert.Equal(PiqDiagnostics.Capacity, diagnostics.ErrorCount);

        // The newest survives; the oldest is what was dropped.
        Assert.Equal($"failure {PiqDiagnostics.Capacity + 4}", diagnostics.Entries[0].Message);
        Assert.DoesNotContain(diagnostics.Entries, entry => entry.Message == "failure 0");
    }

    [Fact]
    public void ABlankMessageOrSourceIsNamedRatherThanDroppedAndClearEmptiesTheSink()
    {
        var diagnostics = new PiqDiagnostics();
        var changes = 0;
        diagnostics.Changed += () => changes++;

        var entry = diagnostics.Report(PiqDiagnosticSeverity.Warning, "  ", "  ");
        Assert.NotNull(entry);
        Assert.Equal("Client", entry!.Source);
        Assert.Contains("without a message", entry.Message, StringComparison.Ordinal);

        diagnostics.Clear();

        Assert.Empty(diagnostics.Entries);
        Assert.Equal(0, diagnostics.ErrorCount);
        Assert.Equal(0, diagnostics.WarningCount);
        Assert.False(diagnostics.HasIssues);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void WorkflowAdmitsInformationAndStillCountsOnlyIssues()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        var entry = diagnostics.Report(PiqDiagnosticSeverity.Info, "API", "GET /api/opportunities answered 200 in 12 ms");

        Assert.NotNull(entry);
        Assert.Equal(PiqDiagnosticSeverity.Info, entry!.Severity);

        // The panel's counts are issue counts: an information entry must not open the panel or redden the dot.
        Assert.Equal(0, diagnostics.ErrorCount);
        Assert.Equal(0, diagnostics.WarningCount);
        Assert.False(diagnostics.HasIssues);
        Assert.False(diagnostics.Entries[0].Severity == PiqDiagnosticSeverity.Warning);
    }

    [Fact]
    public void VerboseIsTheOnlyLevelThatAdmitsALifecycleLine()
    {
        var diagnostics = new PiqDiagnostics();

        // At the quiet default neither helper records anything.
        Assert.Null(diagnostics.Trace("API", "GET /api/opportunities answered 200 in 1 ms"));
        Assert.Null(diagnostics.TraceVerbose("Navigation", "Navigated to /opportunities"));
        Assert.Empty(diagnostics.Entries);

        // Workflow records the call but not the navigation/session lines.
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);
        Assert.NotNull(diagnostics.Trace("API", "GET /api/opportunities answered 200 in 1 ms"));
        Assert.Null(diagnostics.TraceVerbose("Navigation", "Navigated to /opportunities"));
        Assert.Single(diagnostics.Entries);

        // Verbose records both.
        diagnostics.SetTraceLevel(PiqTraceLevel.Verbose);
        Assert.NotNull(diagnostics.TraceVerbose("Navigation", "Navigated to /opportunities"));
        Assert.Equal(2, diagnostics.Entries.Count);
        Assert.All(diagnostics.Entries, entry => Assert.Equal(PiqDiagnosticSeverity.Info, entry.Severity));
    }

    [Fact]
    public void SettingTheLevelPublishesOnceAndTheSameLevelIsANoOp()
    {
        var diagnostics = new PiqDiagnostics();
        var changes = 0;
        diagnostics.Changed += () => changes++;

        Assert.True(diagnostics.SetTraceLevel(PiqTraceLevel.Workflow));
        Assert.False(diagnostics.SetTraceLevel(PiqTraceLevel.Workflow));
        Assert.True(diagnostics.SetTraceLevel(PiqTraceLevel.Verbose));
        Assert.True(diagnostics.SetTraceLevel(PiqTraceLevel.Failures));

        Assert.Equal(3, changes);
        Assert.Equal(PiqTraceLevel.Failures, diagnostics.TraceLevel);
    }

    [Fact]
    public void FailuresAreRecordedAtEveryLevel()
    {
        foreach (var level in PiqTraceLevels.All)
        {
            var diagnostics = new PiqDiagnostics();
            diagnostics.SetTraceLevel(level);

            Assert.NotNull(diagnostics.Report(PiqDiagnosticSeverity.Warning, "API", "GET /x answered 404"));
            Assert.NotNull(diagnostics.Report(PiqDiagnosticSeverity.Error, "API", "GET /y could not be reached"));

            Assert.Equal(2, diagnostics.Entries.Count);
            Assert.Equal(1, diagnostics.ErrorCount);
            Assert.Equal(1, diagnostics.WarningCount);
        }
    }

    [Fact]
    public void InformationSharesTheBoundAndIsEvictedBeforeAnyFailure()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        // Fill the sink: the one Info entry is the oldest and the first thing an issue may displace.
        diagnostics.Report(PiqDiagnosticSeverity.Info, "API", "GET /api/opportunities answered 200 in 3 ms");
        for (var index = 0; index < PiqDiagnostics.Capacity - 1; index++)
        {
            diagnostics.Report(PiqDiagnosticSeverity.Error, "API", $"failure {index}");
        }

        Assert.Equal(PiqDiagnostics.Capacity, diagnostics.Entries.Count);
        Assert.Equal(PiqDiagnostics.Capacity - 1, diagnostics.ErrorCount);

        diagnostics.Report(PiqDiagnosticSeverity.Error, "API", "the failure that made room");

        Assert.Equal(PiqDiagnostics.Capacity, diagnostics.Entries.Count);
        Assert.Equal(PiqDiagnostics.Capacity, diagnostics.ErrorCount);
        Assert.DoesNotContain(diagnostics.Entries, entry => entry.Severity == PiqDiagnosticSeverity.Info);
    }

    [Fact]
    public void InformationNeverEvictsAFailureAndIsDroppedWhenThereIsNoRoom()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        for (var index = 0; index < PiqDiagnostics.Capacity; index++)
        {
            diagnostics.Report(PiqDiagnosticSeverity.Error, "API", $"failure {index}");
        }

        var information = diagnostics.Report(PiqDiagnosticSeverity.Info, "API", "GET /api/opportunities answered 200 in 3 ms");

        Assert.Null(information);
        Assert.Equal(PiqDiagnostics.Capacity, diagnostics.Entries.Count);
        Assert.Equal(PiqDiagnostics.Capacity, diagnostics.ErrorCount);
        Assert.DoesNotContain(diagnostics.Entries, entry => entry.Severity == PiqDiagnosticSeverity.Info);
    }

    [Fact]
    public void InformationIsBoundedWhenItIsTheOnlyThingHeld()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        for (var index = 0; index < PiqDiagnostics.Capacity + 5; index++)
        {
            diagnostics.Report(PiqDiagnosticSeverity.Info, "API", $"trace {index}");
        }

        Assert.Equal(PiqDiagnostics.Capacity, diagnostics.Entries.Count);
        Assert.Equal($"trace {PiqDiagnostics.Capacity + 4}", diagnostics.Entries[0].Message);
        Assert.DoesNotContain(diagnostics.Entries, entry => entry.Message == "trace 0");
        Assert.Equal(0, diagnostics.ErrorCount);
        Assert.Equal(0, diagnostics.WarningCount);
    }

    [Fact]
    public void ThePanelIsCollapsedByDefaultAndExpandsWhenAnIssueArrives()
    {
        var panel = File.ReadAllText(Path.Combine(ClientRoot, "Components", "PiqDiagnosticsPanel.razor"));

        // Collapsed is the default, and the growth of the issue count is what opens it: a quiet page stays a thin bar.
        // WAVE-3.14 (DEC-137): the open state is shared with the drawer, so the growth rule goes through the view.
        Assert.Contains("private int lastIssueCount;", panel, StringComparison.Ordinal);
        Assert.Contains("if (issues > lastIssueCount)", panel, StringComparison.Ordinal);
        Assert.Contains("View.Expand();", panel, StringComparison.Ordinal);
        Assert.Contains("View.IsExpanded", panel, StringComparison.Ordinal);
        Assert.DoesNotContain("private bool expanded;", panel, StringComparison.Ordinal);

        // It is fed by the sink and by the browser, and it lets go of both — and of the shared view.
        Assert.Contains("@implements IDisposable", panel, StringComparison.Ordinal);
        Assert.Contains("Diagnostics.Changed += OnDiagnosticsChanged", panel, StringComparison.Ordinal);
        Assert.Contains("Diagnostics.Changed -= OnDiagnosticsChanged", panel, StringComparison.Ordinal);
        Assert.Contains("View.Changed +=", panel, StringComparison.Ordinal);
        Assert.Contains("View.Changed -=", panel, StringComparison.Ordinal);
        Assert.Contains("[JSInvokable]", panel, StringComparison.Ordinal);
        Assert.Contains("ReportBrowserIssue", panel, StringComparison.Ordinal);
        Assert.Contains("piq-diagnostics.js", panel, StringComparison.Ordinal);
    }


    private static string ClientRoot => Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm");

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "PIQ.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory!.FullName;
    }
}
