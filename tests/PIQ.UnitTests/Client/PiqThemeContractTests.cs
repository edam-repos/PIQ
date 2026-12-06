using System.Text.RegularExpressions;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the theme contract the client now has (<c>WAVE-3.7</c>): <b>light is the default</b>, dark is one attribute
/// away, both palettes define exactly the same variables so a panel cannot fall back to a hard-coded colour, and the two
/// chart engines read their colours from CSS instead of carrying a private palette of their own.
/// </summary>
/// <remarks>
/// A browser is not available to this suite, so what can be proven without one is proven by reading the source the
/// browser would load — the same posture <c>PiqChartInteropContractTests</c> takes. Whether the page renders is still
/// build + unit + host facts (<c>DEC-066</c>, <c>DEC-091</c>).
/// </remarks>
public sealed class PiqThemeContractTests
{
    private static readonly string ClientRoot = Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm");

    private static string Shell => File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "index.html"));

    private static string Stylesheet => File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "css", "app.css"));

    private static string ThemeModule => File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "js", "piq-theme.js"));

    private static string PriceChart => File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "js", "piq-price-chart.js"));

    private static string Mermaid => File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "js", "piq-mermaid.js"));

    [Fact]
    public void TheShellDefaultsToLightAndAppliesAStoredChoiceBeforeTheFirstPaint()
    {
        var shell = Shell;

        // No JavaScript, no storage: light. The attribute is on <html> so the stylesheet sees it before anything paints.
        // WAVE-3.44 (WI-0225): the shell also carries the build marker, so the theme contract asserts the attribute rather than the
        // whole tag; a stale tab is then distinguishable from a broken fix.
        Assert.Contains("data-theme=\"light\"", shell, StringComparison.Ordinal);
        Assert.Contains("data-piq-build=\"", shell, StringComparison.Ordinal);
        Assert.Contains("content=\"#f6f8fa\"", shell, StringComparison.Ordinal);

        // The inline script is in the head, reads the same key the module writes, and defaults a missing or refused
        // value to light rather than leaving the attribute unset.
        Assert.Contains("localStorage.getItem('piq-theme')", shell, StringComparison.Ordinal);
        Assert.Contains("stored === 'dark' ? 'dark' : 'light'", shell, StringComparison.Ordinal);

        var scriptIndex = shell.IndexOf("localStorage.getItem('piq-theme')", StringComparison.Ordinal);
        var stylesheetIndex = shell.IndexOf("css/app.css", StringComparison.Ordinal);
        Assert.True(scriptIndex >= 0 && stylesheetIndex > scriptIndex, "The stored theme must be applied before the stylesheet link.");
    }

    [Fact]
    public void BothPalettesDefineExactlyTheSameColourTokens()
    {
        var light = ColourTokens(ExtractBlock(Stylesheet, ":root {"));
        var dark = ColourTokens(ExtractBlock(Stylesheet, "html[data-theme=\"dark\"] {"));

        Assert.NotEmpty(light);
        Assert.NotEmpty(dark);

        // A colour token that only one palette defines is a panel that silently keeps the other theme's colour; the
        // radius and other geometry are shared and deliberately not repeated.
        Assert.Equal(light.Order(), dark.Order());

        // The tokens the shell itself uses, so "light by default" is not only an attribute.
        Assert.Contains("--piq-bg", light);
        Assert.Contains("--piq-text", light);
        Assert.Contains("--piq-surface", light);
        Assert.Contains("--piq-chart-text", light);
    }

    [Fact]
    public void NoPaletteTokenRefersToItself()
    {
        // A token defined as var(--itself) is empty at runtime and silently drops a colour. The mechanical rewrite that
        // produced this wave's palette is exactly the kind of edit that introduces one, so it is pinned.
        Assert.DoesNotMatch(@"(?m)^\s*(--[a-z0-9-]+)\s*:\s*var\(\1\)", Stylesheet);
    }

    [Fact]
    public void TheModuleOwnsTheAttributeAndAnnouncesEveryChange()
    {
        var module = ThemeModule;

        Assert.Contains("export function get()", module, StringComparison.Ordinal);
        Assert.Contains("export function set(", module, StringComparison.Ordinal);
        Assert.Contains("export function toggle()", module, StringComparison.Ordinal);
        Assert.Contains("const StorageKey = 'piq-theme';", module, StringComparison.Ordinal);
        Assert.Contains("const EventName = 'piq-theme-changed';", module, StringComparison.Ordinal);
        Assert.Contains("root.setAttribute('data-theme', theme)", module, StringComparison.Ordinal);
        Assert.Contains("dispatchEvent(new CustomEvent(EventName", module, StringComparison.Ordinal);

        // Exactly one theme module, and neither chart engine writes the attribute behind its back. The only other
        // writer is the shell's inline pre-paint script, which sets the default and is asserted above.
        foreach (var other in new[] { PriceChart, Mermaid })
        {
            Assert.DoesNotContain("setAttribute('data-theme'", other, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void BothChartEnginesReadThePaletteFromTheStylesheetAndFollowAChange()
    {
        // The price chart: no private palette, and it listens for the theme event so a drawn chart follows the page.
        Assert.Contains("getPropertyValue(name)", PriceChart, StringComparison.Ordinal);
        Assert.Contains("--piq-chart-text", PriceChart, StringComparison.Ordinal);
        Assert.Contains("document.addEventListener('piq-theme-changed'", PriceChart, StringComparison.Ordinal);
        Assert.Contains("state.candles.applyOptions(", PriceChart, StringComparison.Ordinal);
        Assert.DoesNotContain("#58a6ff", PriceChart, StringComparison.OrdinalIgnoreCase);

        // The diagram engine draws its own SVG, so it chooses the engine theme and repaints what is already drawn: the
        // hard-coded dark theme is gone and the document attribute decides.
        Assert.Contains("function diagramTheme()", Mermaid, StringComparison.Ordinal);
        Assert.Contains("data-theme", Mermaid, StringComparison.Ordinal);
        Assert.Contains("document.addEventListener('piq-theme-changed'", Mermaid, StringComparison.Ordinal);
        Assert.Contains("void repaint(state)", Mermaid, StringComparison.Ordinal);
        Assert.DoesNotContain("theme: 'dark',", Mermaid, StringComparison.Ordinal);
    }

    private static string ExtractBlock(string css, string selector)
    {
        var start = css.IndexOf(selector, StringComparison.Ordinal);
        Assert.True(start >= 0, $"The stylesheet has no block for {selector}");

        var end = css.IndexOf('}', start);
        Assert.True(end > start, $"The block for {selector} is not closed.");

        return css[start..end];
    }

    private static string[] ColourTokens(string block) =>
        Regex.Matches(block, @"(?m)^\s*(--[a-z0-9-]+)\s*:\s*(#|rgba?\(|hsl)")
            .Select(match => match.Groups[1].Value)
            .ToArray();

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
