using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the grouping contract (<c>WAVE-3.22</c>, <c>DEC-147</c>) at its call sites and its markup: the two actions that
/// drive calls open one scope each, the panel renders an action as a block through one entry view, the route is its own
/// grid row rather than part of the message, and the API boundary passes it separately. Whether it paints is the render
/// check's evidence.
/// </summary>
public sealed class PiqDiagnosticsGroupContractTests
{
    private static readonly string ClientRoot = Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm");

    private static string Panel => File.ReadAllText(Path.Combine(ClientRoot, "Components", "PiqDiagnosticsPanel.razor"));

    private static string EntryView => File.ReadAllText(Path.Combine(ClientRoot, "Components", "PiqDiagnosticsEntryView.razor"));

    private static string Opportunities => File.ReadAllText(Path.Combine(ClientRoot, "Pages", "Opportunities.razor"));

    private static string Stylesheet => File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "css", "app.css"));

    private static string ApiClient =>
        File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Shared", "PiqApiClient.cs"));

    private static string Diagnostics =>
        File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Shared", "PiqDiagnostics.cs"));

    [Fact]
    public void TheActionsThatDriveCallsOpenOneScopeEach()
    {
        Assert.Contains("@inject PiqDiagnostics Diagnostics", Opportunities, StringComparison.Ordinal);

        // The label names the action and its subject, and the call site is the only place that knows them.
        Assert.Contains("Diagnostics.BeginActivity($\"Track {symbol}\")", Opportunities, StringComparison.Ordinal);
        Assert.Contains(
            "Diagnostics.BeginActivity($\"{(request.Restore ? \"Restore\" : \"Archive\")} {request.Symbol}\")",
            Opportunities,
            StringComparison.Ordinal);

        // A scope is closed in a finally-equivalent way: the using declaration disposes it however the action ends.
        Assert.Contains("using var activity = Diagnostics.BeginActivity", Opportunities, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePanelRendersAnActionAsOneBlockThroughOneEntryView()
    {
        Assert.Contains("piq-diagnostics-group", Panel, StringComparison.Ordinal);
        Assert.Contains("piq-diagnostics-group-header", Panel, StringComparison.Ordinal);
        Assert.Contains("piq-diagnostics-group-label", Panel, StringComparison.Ordinal);
        Assert.Contains("piq-diagnostics-group-entries", Panel, StringComparison.Ordinal);
        Assert.Contains("PiqDiagnosticsEntryView Entry=\"entry\"", Panel, StringComparison.Ordinal);

        // One entry view for both a grouped and an ungrouped line: two markups would drift. The two usages are the two
        // branches of the panel (a block and a single line).
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(Panel, "PiqDiagnosticsEntryView Entry=\"entry\"").Count);

        // The header says how many calls, how long and whether anything failed; the counts come from the activity record.
        Assert.Contains("GroupMeta(activity)", Panel, StringComparison.Ordinal);
        Assert.Contains("activity.EntryCount", Panel, StringComparison.Ordinal);
        Assert.Contains("activity.Duration", Panel, StringComparison.Ordinal);
        Assert.Contains("activity.IssueCount", Panel, StringComparison.Ordinal);
        Assert.Contains("no issues", Panel, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRouteIsItsOwnRowInsideTheEntryAndNeverPartOfTheMessageLine()
    {
        Assert.Contains("piq-diagnostics-route", EntryView, StringComparison.Ordinal);
        Assert.Contains("Entry.Route", EntryView, StringComparison.Ordinal);

        // The route is a sibling of the message, not interpolated into it.
        var messageLine = EntryView
            .Split('\n')
            .First(line => line.Contains("piq-diagnostics-message", StringComparison.Ordinal));
        Assert.Contains("Entry.Message", messageLine, StringComparison.Ordinal);
        Assert.DoesNotContain("Route", messageLine, StringComparison.Ordinal);

        // The stylesheet gives it the whole grid row, so it can never widen the message column.
        var rule = Stylesheet[Stylesheet.IndexOf(".piq-diagnostics-route {", StringComparison.Ordinal)..];
        rule = rule[..rule.IndexOf('}')];
        Assert.Contains("grid-column: 1 / -1", rule, StringComparison.Ordinal);
        Assert.Contains("word-break", rule, StringComparison.Ordinal);
    }

    [Fact]
    public void TheApiBoundaryPassesTheRouteSeparatelyAndKeepsItPathOnly()
    {
        Assert.Contains("route: Route(request)", ApiClient, StringComparison.Ordinal);
        Assert.Contains("request.RequestUri?.AbsolutePath", ApiClient, StringComparison.Ordinal);
        Assert.DoesNotContain("PathAndQuery", ApiClient, StringComparison.Ordinal);

        // The message no longer repeats the route; the entry carries it in its own field.
        Assert.DoesNotContain("{request.Method} {Route(request)}", ApiClient, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSinkKeepsOneBoundForEntriesAndOneForActions()
    {
        Assert.Contains("public const int Capacity = 200;", Diagnostics, StringComparison.Ordinal);
        Assert.Contains("public const int ActivityCapacity = 50;", Diagnostics, StringComparison.Ordinal);
        Assert.Contains("_activities.RemoveAt(_activities.Count - 1)", Diagnostics, StringComparison.Ordinal);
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
