using System.Text.Json;
using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the diagnostics sink (<c>WAVE-3.10</c>, <c>DEC-129</c>) and the detail binding the lead's click exposed: the
/// opportunity detail payload carries an <c>industry</c> object beside its <c>summary</c>, and reading it as a summary
/// was a deserialization error rather than a page.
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
        Assert.Equal("Client", entry.Source);
        Assert.Contains("without a message", entry.Message, StringComparison.Ordinal);

        diagnostics.Clear();

        Assert.Empty(diagnostics.Entries);
        Assert.Equal(0, diagnostics.ErrorCount);
        Assert.Equal(0, diagnostics.WarningCount);
        Assert.False(diagnostics.HasIssues);
        Assert.Equal(2, changes);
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

    [Fact]
    public void ThePanelIsPartOfThePageAndNotAFloatingOverlay()
    {
        var layout = File.ReadAllText(Path.Combine(ClientRoot, "Layout", "PiqMainLayout.razor"));
        var stylesheet = File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "css", "app.css"));

        // WAVE-3.12 (DEC-133): the panel renders inside the page's main column, below the content, so it reports beside
        // the surface it explains. The lead's direction was explicit: not floating at the bottom or the right.
        var main = layout.IndexOf("<main class=\"piq-main\">", StringComparison.Ordinal);
        var panel = layout.IndexOf("<PiqDiagnosticsPanel />", StringComparison.Ordinal);
        var mainEnd = layout.IndexOf("</main>", StringComparison.Ordinal);

        Assert.True(main >= 0, "The shell must render a main.piq-main column.");
        Assert.True(panel > main && panel < mainEnd, "The diagnostics panel must render inside main.piq-main, in the page.");

        // And its rule carries no fixed positioning or stacking: an overlay, or a dock, would be a new decision.
        var rule = RuleBlock(stylesheet, ".piq-diagnostics {");

        Assert.DoesNotContain("position: fixed", rule, StringComparison.Ordinal);
        Assert.DoesNotContain("position: absolute", rule, StringComparison.Ordinal);
        Assert.DoesNotContain("z-index", rule, StringComparison.Ordinal);
        Assert.DoesNotContain("right:", rule, StringComparison.Ordinal);
        Assert.DoesNotContain("bottom:", rule, StringComparison.Ordinal);
    }

    private static string ClientRoot => Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm");

    private static string RuleBlock(string css, string selector)
    {
        var start = css.IndexOf(selector, StringComparison.Ordinal);
        Assert.True(start >= 0, $"The stylesheet has no block for {selector}");

        var end = css.IndexOf('}', start);
        Assert.True(end > start, $"The block for {selector} is not closed.");

        return css[start..end];
    }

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
