namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves the client publish is trimmed to what the chart wrappers can actually load (<c>WI-0105</c>, <c>DEC-076</c>):
/// the <c>plotly-basic</c> build, the ApexCharts locale files and the Ignite UI add-on are excluded, and nothing the
/// client does load is excluded with them.
/// </summary>
/// <remarks>
/// The published size itself is a host measurement, recorded in <c>docs/validation/validation-index.md</c>
/// (<c>WAVE-1.21</c>) — a test cannot see a publish folder. What a test <b>can</b> do is fail when an exclusion is
/// dropped (the weight comes back) or widened (an engine the charts need disappears), which is the failure this file
/// exists to make loud.
/// </remarks>
public sealed class PiqChartBundleTrimTests
{
    private static readonly string ClientRoot = Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm");

    [Fact]
    public void TheClientExcludesTheThreeArtefactsItCannotLoad()
    {
        var project = File.ReadAllText(Path.Combine(ClientRoot, "PIQ.Client.Wasm.csproj"));

        Assert.Contains("plotly-basic-3.7.0.min.js", project, StringComparison.Ordinal);
        Assert.Contains("StartsWith('locales/')", project, StringComparison.Ordinal);
        Assert.Contains("js/features/ignite-ui.js", project, StringComparison.Ordinal);
        Assert.Contains("css/apexcharts-ignite-ui.css", project, StringComparison.Ordinal);

        // The exclusion only counts if it is a StaticWebAsset removal: package assets arrive as items from the
        // package's own props, and a <Content Remove> would leave them in the publish.
        Assert.Contains("<StaticWebAsset Remove=", project, StringComparison.Ordinal);
    }

    [Fact]
    public void TheEnginesTheChartsLoadAreNotExcluded()
    {
        // The comment block explains which engines stay and names them, so the assertions read the executable markup
        // only: an exclusion is a Remove, and a name inside a comment excludes nothing.
        var project = WithoutComments(File.ReadAllText(Path.Combine(ClientRoot, "PIQ.Client.Wasm.csproj")));

        // Plotly's full build draws the surface and the heatmap, apexcharts.full.min.js is imported by the wrapper's
        // ES module, and the vendored candlestick library is the price chart's engine (DEC-069, DEC-072).
        Assert.DoesNotContain("plotly-3.7.0.min.js", project, StringComparison.Ordinal);
        Assert.DoesNotContain("apexcharts.full.min.js", project, StringComparison.Ordinal);
        Assert.DoesNotContain("lightweight-charts", project, StringComparison.Ordinal);
    }

    [Fact]
    public void NoComponentAsksForTheBasicBuildOrALocale()
    {
        var components = Directory.GetFiles(ClientRoot, "*.razor", SearchOption.AllDirectories);

        Assert.NotEmpty(components);

        foreach (var component in components)
        {
            var markup = File.ReadAllText(component);

            // The trim's justification, pinned: nothing sets UseBasicVersion (which would 404 the excluded build) and
            // nothing configures a chart locale (which would 404 the excluded locale files).
            Assert.DoesNotContain("UseBasicVersion", markup, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Locale", markup, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static string WithoutComments(string project) =>
        System.Text.RegularExpressions.Regex.Replace(project, "<!--.*?-->", string.Empty,
            System.Text.RegularExpressions.RegexOptions.Singleline);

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
