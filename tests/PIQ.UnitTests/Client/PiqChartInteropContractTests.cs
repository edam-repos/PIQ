using System.Text.RegularExpressions;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves the client's one hand-written JS interop surface is the surface the component calls (<c>WI-0037</c>,
/// <c>DEC-069</c>, <c>DEC-071</c>), that the vendored chart library and its licence travel inside the application's own
/// <c>wwwroot</c>, and that no chart asset is fetched from a CDN — the origin boundary this platform refuses to widen
/// with a third party that would see every analyst's page load.
/// </summary>
/// <remarks>
/// A browser is not available to this suite, so what can be proven without one is proven here: the exports exist by the
/// names the C# passes to <c>InvokeVoidAsync</c>, disposal really removes the chart, and the asset is local. Whether
/// the chart paints is still build + unit + host facts (<c>DEC-066</c>).
/// </remarks>
public sealed class PiqChartInteropContractTests
{
    private static readonly string ClientRoot = Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm");

    [Fact]
    public void TheModuleExportsTheEntryPointsTheComponentInvokes()
    {
        var module = File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "js", "piq-price-chart.js"));

        Assert.Contains("export function isAvailable(", module, StringComparison.Ordinal);
        Assert.Contains("export function render(", module, StringComparison.Ordinal);
        Assert.Contains("export function update(", module, StringComparison.Ordinal);
        Assert.Contains("export function dispose(", module, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePayloadsGrewArgumentsRatherThanExports()
    {
        var module = File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "js", "piq-price-chart.js"));

        // The surface stays four names; the drawing calls take the served line and the served overlay as payloads
        // (DEC-082, WAVE-4.10).
        Assert.Equal(4, Regex.Matches(module, @"(?m)^export function ").Count);
        Assert.Contains("export function render(elementId, rows, line, overlay)", module, StringComparison.Ordinal);
        Assert.Contains("export function update(handle, rows, line, overlay)", module, StringComparison.Ordinal);
        Assert.DoesNotContain("export function drawLine(", module, StringComparison.Ordinal);
        Assert.DoesNotContain("export function drawOverlay(", module, StringComparison.Ordinal);
    }

    [Fact]
    public void TheOverlayDrawsTheServedPointsAndIsRemovedWhenNoPatternIsServed()
    {
        var module = File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "js", "piq-price-chart.js"));

        // A series for the measured points and price lines for the pivot and the target, both from the payload.
        Assert.Contains("function applyOverlay(state, overlay)", module, StringComparison.Ordinal);
        Assert.Contains("pointMarkersVisible: true", module, StringComparison.Ordinal);
        Assert.Contains("state.candles.createPriceLine(", module, StringComparison.Ordinal);
        Assert.Contains("value: Number(point.value)", module, StringComparison.Ordinal);

        // The overlay measures nothing and is taken away when the detection is not a pattern.
        Assert.Contains("state.chart.removeSeries(state.patternSeries)", module, StringComparison.Ordinal);
        Assert.DoesNotContain(".reduce(", module, StringComparison.Ordinal);
    }

    [Fact]
    public void TheLineIsDrawnFromTheServedValuesAndLabelledWithTheServedWindow()
    {
        var module = File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "js", "piq-price-chart.js"));

        // A line series exists, and its label is the window the platform named (DEC-079).
        Assert.Contains("state.chart.addSeries(state.lib.LineSeries", module, StringComparison.Ordinal);
        Assert.Contains("title: line.label", module, StringComparison.Ordinal);

        // The values cross the boundary unchanged; the one place a browser could quietly average is absent.
        Assert.Contains("value: Number(point.value)", module, StringComparison.Ordinal);
        Assert.DoesNotContain(".reduce(", module, StringComparison.Ordinal);
        Assert.DoesNotContain("toAverage", module, StringComparison.Ordinal);

        // No line is an explicit absence that removes the series, never a zero-length line drawn from the candles.
        Assert.Contains("state.chart.removeSeries(state.line)", module, StringComparison.Ordinal);
    }

    [Fact]
    public void DisposalRemovesTheChartAndForgetsItsHandle()
    {
        var module = File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "js", "piq-price-chart.js"));

        Assert.Contains("charts.delete(handle)", module, StringComparison.Ordinal);
        Assert.Contains("state.chart.remove()", module, StringComparison.Ordinal);
        Assert.Contains("state.element.replaceChildren()", module, StringComparison.Ordinal);
    }

    [Fact]
    public void TheVendoredLibraryTravelsWithItsLicenceInsideTheApplication()
    {
        var vendor = Path.Combine(ClientRoot, "wwwroot", "js", "vendor");

        var library = Path.Combine(vendor, "lightweight-charts.standalone.production.js");
        var licence = Path.Combine(vendor, "lightweight-charts.LICENSE");

        Assert.True(File.Exists(library), "The vendored candlestick library is missing from wwwroot/js/vendor.");
        Assert.True(File.Exists(licence), "The vendored library's licence is missing from wwwroot/js/vendor.");
        Assert.True(new FileInfo(library).Length > 100_000, "The vendored library is suspiciously small.");
        Assert.Contains("Apache License", File.ReadAllText(licence), StringComparison.Ordinal);
    }

    [Fact]
    public void TheShellLoadsTheChartLibraryFromItsOwnOriginAndNamesNoExternalScript()
    {
        var index = File.ReadAllText(Path.Combine(ClientRoot, "wwwroot", "index.html"));

        Assert.Contains("src=\"js/vendor/lightweight-charts.standalone.production.js\"", index, StringComparison.Ordinal);

        // A script tag pointing at another origin would be a CDN: an external runtime dependency and a privacy boundary
        // for a client that holds no secret (WAVE-1.18 constraint 5, DEC-069).
        Assert.DoesNotContain("src=\"http", index, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("cdn.", index, StringComparison.OrdinalIgnoreCase);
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
