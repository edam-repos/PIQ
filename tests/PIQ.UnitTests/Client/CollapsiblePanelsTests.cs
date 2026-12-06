using System.Text.RegularExpressions;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the collapsible-panel behaviour (<c>WAVE-3.39</c>, <c>DEC-163</c>): one module enhances the sections the pages already mark, the
/// layout hosts it and restarts it on navigation, the state is remembered per page and title, and print opens everything.
/// </summary>
public sealed class CollapsiblePanelsTests
{
    [Fact]
    public void TheModuleEnhancesEveryZoneAndPanelAndRemembersTheState()
    {
        Assert.Contains("section.piq-zone, section.piq-panel", Module, StringComparison.Ordinal);
        Assert.Contains("'piq.collapse:'", Module, StringComparison.Ordinal);
        Assert.Contains("window.localStorage.setItem", Module, StringComparison.Ordinal);
        Assert.Contains("aria-expanded", Module, StringComparison.Ordinal);
        Assert.Contains("new MutationObserver", Module, StringComparison.Ordinal);
        Assert.Contains("markLongTables", Module, StringComparison.Ordinal);
        Assert.Contains("piq-long-table", Module, StringComparison.Ordinal);
        Assert.Contains("document.addEventListener('click', onClick, true)", Module, StringComparison.Ordinal);
        Assert.Contains("section.appendChild(button)", Module, StringComparison.Ordinal);
        Assert.Contains("export function expandAll", Module, StringComparison.Ordinal);
    }

    [Fact]
    public void TheShellHostsTheBehaviourAndRestartsItOnNavigation()
    {
        Assert.Contains("./js/piq-collapse.js", Layout, StringComparison.Ordinal);
        Assert.Contains("collapseModule.InvokeVoidAsync(\"init\")", Layout, StringComparison.Ordinal);
        Assert.Contains("LocationChanged += OnCollapseLocationChanged", Layout, StringComparison.Ordinal);
    }

    [Fact]
    public void TheCollapsedStateHidesTheBodyAndKeepsTheTitle()
    {
        Assert.Contains("section.piq-zone[data-piq-collapsed=\"true\"] > :not(.piq-zone-header)", Styles, StringComparison.Ordinal);
        Assert.Contains("section.piq-panel[data-piq-collapsed=\"true\"] > :not(h2):not(.piq-collapse-toggle)", Styles, StringComparison.Ordinal);
        Assert.Contains("> .piq-collapse-toggle", Styles, StringComparison.Ordinal);
        Assert.Contains("could not be opened again", Styles, StringComparison.Ordinal);
        Assert.Contains("position: absolute", Styles, StringComparison.Ordinal);
        Assert.Contains("section.piq-panel table", Styles, StringComparison.Ordinal);
        Assert.Contains("section.piq-long-table", Styles, StringComparison.Ordinal);
        Assert.Contains("table-layout: fixed", Styles, StringComparison.Ordinal);
        Assert.Contains("overflow-wrap: anywhere", Styles, StringComparison.Ordinal);
        Assert.Contains("@media print", Styles, StringComparison.Ordinal);
        Assert.Contains(".piq-collapse-toggle", Styles, StringComparison.Ordinal);
    }

    private static string Module => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm", "wwwroot", "js", "piq-collapse.js"));

    private static string Layout => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm", "Layout", "PiqMainLayout.razor"));

    private static string Styles => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm", "wwwroot", "css", "app.css"));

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
