namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the two shell surfaces <c>WAVE-3.13</c> added: the diagnostics panel is <b>docked</b> to the bottom edge of the
/// main panel (<c>DEC-134</c>), and Settings sits at the bottom of the navigation drawer and opens a modal
/// (<c>DEC-135</c>). The rendered geometry and the modal's behaviour are proved by the render check; this suite pins the
/// composition the browser loads, the posture <c>PiqThemeContractTests</c> established.
/// </summary>
public sealed class PiqShellSurfacesTests
{
    private static readonly string ClientRoot = Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm");

    private static string Layout => File.ReadAllText(Path.Combine(ClientRoot, "Layout", "PiqMainLayout.razor"));

    private static string Stylesheet => File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "css", "app.css"));

    private static string Drawer => File.ReadAllText(Path.Combine(ClientRoot, "Shared", "PiqNavDrawer.razor"));

    private static string Settings => File.ReadAllText(Path.Combine(ClientRoot, "Shared", "PiqSettingsDialog.razor"));

    private static string Panel => File.ReadAllText(Path.Combine(ClientRoot, "Components", "PiqDiagnosticsPanel.razor"));

    [Fact]
    public void TheDiagnosticsPanelIsDockedToTheFarRightOfTheWindowAndNotInTheDrawer()
    {
        // WAVE-3.17 (DEC-142): the panel is anchored in the workspace — its top is the banner's bottom, its right is the
        // window's edge — and the page reserves its width.
        var mainEnd = Layout.IndexOf("</main>", StringComparison.Ordinal);
        var panel = Layout.IndexOf("<PiqDiagnosticsPanel />", StringComparison.Ordinal);

        Assert.True(mainEnd >= 0, "The shell must render a main.piq-main area.");
        Assert.True(panel > mainEnd, "The diagnostics panel must sit outside the page column, in the workspace.");

        var layoutCss = File.ReadAllText(Path.Combine(ClientRoot, "Layout", "PiqMainLayout.razor.css"));
        Assert.Contains("position: relative;", RuleBlock(layoutCss, ".piq-workspace {"), StringComparison.Ordinal);
        Assert.Contains("padding-right: 3rem;", RuleBlock(layoutCss, ".piq-main {"), StringComparison.Ordinal);
        Assert.Contains(
            "padding-right: min(22rem, 40vw);",
            RuleBlock(layoutCss, ".piq-shell.has-diagnostics-open .piq-main {"),
            StringComparison.Ordinal);

        // Docked: anchored in the workspace, so it starts below the banner and ends at the window's bottom.
        var rule = RuleBlock(Stylesheet, ".piq-diagnostics {");

        Assert.Contains("position: absolute;", rule, StringComparison.Ordinal);
        Assert.Contains("top: 0;", rule, StringComparison.Ordinal);
        Assert.Contains("right: 0;", rule, StringComparison.Ordinal);
        Assert.Contains("bottom: 0;", rule, StringComparison.Ordinal);
        Assert.Contains("width: 3rem;", rule, StringComparison.Ordinal);
        Assert.DoesNotContain("margin", rule, StringComparison.Ordinal);

        // The title is the single word (DEC-142), and the rail keeps the dot clear of the border.
        Assert.Contains("piq-diagnostics-rail-label\">Diagnostics</span>", Panel, StringComparison.Ordinal);
        Assert.DoesNotContain("piq-diagnostics-rail-count", Panel, StringComparison.Ordinal);

        // It left the tray: the drawer names no Diagnostics entry.
        Assert.DoesNotContain("piq-nav-diagnostics", Drawer, StringComparison.Ordinal);
        Assert.DoesNotContain("PiqDiagnosticsView", Drawer, StringComparison.Ordinal);
    }

    [Fact]
    public void SettingsLiveAtTheBottomOfTheDrawerAndOpenAModal()
    {
        // The drawer: an action pinned to its bottom, not a route.
        Assert.Contains("piq-nav-settings", Drawer, StringComparison.Ordinal);
        Assert.Contains("OnOpenSettings", Drawer, StringComparison.Ordinal);
        Assert.Contains("Settings", Drawer, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"settings\"", Drawer, StringComparison.Ordinal);
        Assert.Contains("margin-top: auto;", RuleBlock(Stylesheet, ".piq-nav-settings {"), StringComparison.Ordinal);

        // The modal: dialog semantics, a keyboard exit, the one stored preference, and no storage of its own.
        Assert.Contains("role=\"dialog\"", Settings, StringComparison.Ordinal);
        Assert.Contains("aria-modal=\"true\"", Settings, StringComparison.Ordinal);
        Assert.Contains("Escape", Settings, StringComparison.Ordinal);
        Assert.Contains("./js/piq-theme.js", Settings, StringComparison.Ordinal);
        Assert.Contains("\"set\"", Settings, StringComparison.Ordinal);
        Assert.DoesNotContain("localStorage", Settings, StringComparison.Ordinal);
        Assert.Contains("Sign out", Settings, StringComparison.Ordinal);

        foreach (var section in new[] { "Appearance", "Session", "About" })
        {
            Assert.Contains(section, Settings, StringComparison.Ordinal);
        }

        // The shell owns the open state and renders the dialog.
        Assert.Contains("<PiqSettingsDialog", Layout, StringComparison.Ordinal);
        Assert.Contains("settingsOpen", Layout, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDiagnosticsPanelHasARailAndOneSharedState()
    {
        // WAVE-3.15 (DEC-138): the collapsed panel is a rail, and the open state stays in one place.
        var panel = File.ReadAllText(Path.Combine(ClientRoot, "Components", "PiqDiagnosticsPanel.razor"));

        Assert.Contains("piq-diagnostics-rail", panel, StringComparison.Ordinal);
        Assert.Contains("piq-diagnostics-rail-label", panel, StringComparison.Ordinal);
        Assert.Contains("PiqDiagnosticsView View", panel, StringComparison.Ordinal);
        Assert.Contains("View.IsExpanded", panel, StringComparison.Ordinal);
        Assert.DoesNotContain("private bool expanded;", panel, StringComparison.Ordinal);
        Assert.Contains(
            "AddScoped<PiqDiagnosticsView>()",
            File.ReadAllText(Path.Combine(ClientRoot, "Program.cs")),
            StringComparison.Ordinal);
    }

    [Fact]
    public void TheTopBarEndsInAOneWordUserMenuWithSignOutInside()
    {
        // WAVE-3.15 (DEC-139): one short word on the bar, the full identity and Sign out inside the menu. The old
        // full-sentence label and the permanent sign-out button are gone.
        var topbar = File.ReadAllText(Path.Combine(ClientRoot, "Shared", "PiqTopAppBar.razor"));

        Assert.Contains("piq-user-button", topbar, StringComparison.Ordinal);
        Assert.Contains("PiqDisplayName.Short", topbar, StringComparison.Ordinal);
        Assert.Contains("role=\"menu\"", topbar, StringComparison.Ordinal);
        Assert.Contains("Sign out", topbar, StringComparison.Ordinal);
        Assert.Contains("aria-haspopup=\"menu\"", topbar, StringComparison.Ordinal);
        Assert.DoesNotContain("SessionLabel", topbar, StringComparison.Ordinal);

        // WAVE-3.15 (DEC-140): the agent control applies to a selected opportunity only.
        Assert.Contains("Session.SelectedOpportunityId is null", topbar, StringComparison.Ordinal);
    }

    [Fact]
    public void TheTopBarNoLongerCarriesAThemeControl()
    {
        // WAVE-3.14 (DEC-136): one preference, one control — the settings modal's Appearance section.
        var topbar = File.ReadAllText(Path.Combine(ClientRoot, "Shared", "PiqTopAppBar.razor"));

        Assert.DoesNotContain("piq-theme.js", topbar, StringComparison.Ordinal);
        Assert.DoesNotContain("ToggleTheme", topbar, StringComparison.Ordinal);
        Assert.DoesNotContain("Dark theme", topbar, StringComparison.Ordinal);
        Assert.DoesNotContain("PiqChartTheme", topbar, StringComparison.Ordinal);
    }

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
