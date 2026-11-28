using System.Text.RegularExpressions;
using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the palette contract the two Blazor-rendered chart libraries now have (<c>WAVE-3.11</c>, <c>WI-0170</c>):
/// the colours come from the stylesheet's own tokens, the light fallback is that stylesheet's light palette rather than
/// a second one, the JavaScript seam owns no colour of its own, and neither chart component writes one.
/// </summary>
/// <remarks>
/// The rendered result is proved by the render check (<c>DEC-131</c>), not here: this suite has no browser. What it can
/// prove it proves by reading the source the browser loads — the posture <c>PiqThemeContractTests</c> established.
/// </remarks>
public sealed class PiqChartThemeContractTests
{
    private static readonly string ClientRoot = Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm");

    private static string Stylesheet => File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "css", "app.css"));

    private static string PaletteModule => File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "js", "piq-chart-theme.js"));

    private static string Attribution => File.ReadAllText(Path.Combine(ClientRoot, "Components", "PiqReturnAttribution.razor"));

    private static string Surfaces => File.ReadAllText(Path.Combine(ClientRoot, "Components", "PiqRiskSurfaces.razor"));

    private static string Startup => File.ReadAllText(Path.Combine(ClientRoot, "Program.cs"));

    [Fact]
    public void TheLightFallbackIsTheStylesheetsOwnLightPalette()
    {
        var light = ExtractBlock(Stylesheet, ":root {");

        // A fallback that is not the stylesheet's value is a second palette: the exact defect DEC-127 forbids, hidden in
        // C# where a CSS test cannot see it. Each field is compared against the token the module reads for it.
        Assert.Equal(Token(light, "--piq-chart-text"), PiqChartPalette.Light.Text);
        Assert.Equal(Token(light, "--piq-chart-grid"), PiqChartPalette.Light.Grid);
        Assert.Equal(Token(light, "--piq-chart-axis"), PiqChartPalette.Light.Axis);
        Assert.Equal(Token(light, "--piq-chart-line"), PiqChartPalette.Light.Line);
        Assert.Equal(Token(light, "--piq-surface"), PiqChartPalette.Light.Surface);
        Assert.Equal(Token(light, "--piq-border"), PiqChartPalette.Light.Border);
        Assert.Equal(Token(light, "--piq-text"), PiqChartPalette.Light.TextStrong);
        Assert.Equal("light", PiqChartPalette.Light.Theme);
    }

    [Fact]
    public void EveryTokenTheModuleReadsIsDefinedInBothPalettes()
    {
        var light = ExtractBlock(Stylesheet, ":root {");
        var dark = ExtractBlock(Stylesheet, "html[data-theme=\"dark\"] {");

        foreach (var token in new[]
                 {
                     "--piq-chart-text", "--piq-chart-grid", "--piq-chart-axis", "--piq-chart-line",
                     "--piq-surface", "--piq-border", "--piq-text",
                 })
        {
            Assert.Contains(token, PaletteModule, StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(Token(light, token)), $"{token} is not defined in the light palette.");
            Assert.False(string.IsNullOrWhiteSpace(Token(dark, token)), $"{token} is not defined in the dark palette.");
        }
    }

    [Fact]
    public void ABlankReadIsFilledFromTheFallbackAndNeverBecomesAnEmptyColour()
    {
        var blank = new PiqChartPalette("  ", string.Empty, null!, "", " ", "", null!, "");

        var filled = PiqChartPalette.Coalesce(blank, PiqChartPalette.Light);

        Assert.Equal(PiqChartPalette.Light, filled);
        Assert.Equal(PiqChartPalette.Light, PiqChartPalette.Coalesce(null, PiqChartPalette.Light));
    }

    [Fact]
    public void APartiallyReadDarkPaletteKeepsItsValuesAndFillsOnlyTheGaps()
    {
        var read = new PiqChartPalette("#94a3b8", "", "", "#58a6ff", "", "", "", "dark");

        var palette = PiqChartPalette.Coalesce(read, PiqChartPalette.Light);

        Assert.True(palette.IsDark);
        Assert.Equal("#94a3b8", palette.Text);
        Assert.Equal("#58a6ff", palette.Line);
        Assert.Equal(PiqChartPalette.Light.Grid, palette.Grid);
        Assert.Equal(PiqChartPalette.Light.Surface, palette.Surface);
    }

    [Fact]
    public void TheModuleReadsTokensAndAnnouncesTheChangeButOwnsNoColour()
    {
        // It reads the computed styles, subscribes to the one theme event and calls back into .NET.
        Assert.Contains("getPropertyValue(name)", PaletteModule, StringComparison.Ordinal);
        Assert.Contains("document.addEventListener('piq-theme-changed'", PaletteModule, StringComparison.Ordinal);
        Assert.Contains("invokeMethodAsync('OnThemeChanged')", PaletteModule, StringComparison.Ordinal);

        // The one owner of the attribute is js/piq-theme.js: this module must not become a second writer, and it must
        // not carry a palette of literals.
        Assert.DoesNotContain("setAttribute('data-theme'", PaletteModule, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"#[0-9a-f]{6}", PaletteModule);
        Assert.DoesNotMatch(@"rgba?\(\s*\d", PaletteModule);
    }

    [Fact]
    public void NeitherChartComponentCarriesAColourOfItsOwnAndBothFollowAThemeChange()
    {
        foreach (var component in new[] { Attribution, Surfaces })
        {
            // No literal colour: every value arrives in the palette the module read.
            Assert.DoesNotMatch(@"#[0-9a-f]{6}", component);
            Assert.DoesNotMatch(@"rgba?\(\s*\d", component);

            // Subscribed and disposed, so a toggle repaints the panel and a torn-down panel stops listening.
            Assert.Contains("ChartTheme.Changed +=", component, StringComparison.Ordinal);
            Assert.Contains("ChartTheme.Changed -=", component, StringComparison.Ordinal);
            Assert.Contains("ChartTheme.Palette", component, StringComparison.Ordinal);
        }

        Assert.Contains("BuildOptions(PiqChartPalette palette)", Attribution, StringComparison.Ordinal);
        Assert.Contains("BuildLayout(PiqChartPalette palette)", Surfaces, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePaletteIsRegisteredOnceForThePage()
    {
        Assert.Contains("AddScoped<PiqChartTheme>()", Startup, StringComparison.Ordinal);
    }

    private static string Token(string block, string name)
    {
        var match = Regex.Match(block, $@"(?m)^\s*{Regex.Escape(name)}\s*:\s*([^;]+);");
        Assert.True(match.Success, $"The stylesheet block does not define {name}.");

        return match.Groups[1].Value.Trim();
    }

    private static string ExtractBlock(string css, string selector)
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
