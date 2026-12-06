using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the catalog viewer (<c>WAVE-3.40</c>, <c>WI-0220</c>, <c>DEC-164</c>): the client lists what the catalog recorded and reads one
/// artifact's bytes by category and file name; the page shows the list, previews text under a cap, and never renders a document inline in
/// the platform's origin.
/// </summary>
public sealed class ArtifactViewerTests
{
    [Fact]
    public void TheDetailPageCarriesTheArtifactsPanel()
    {
        Assert.Contains("data-action=\"artifacts-panel\"", Page, StringComparison.Ordinal);
        Assert.Contains("Sources &amp; artifacts", Page, StringComparison.Ordinal);
        Assert.Contains("GetOpportunityArtifactsAsync", Page, StringComparison.Ordinal);
        Assert.Contains("IsPreviewable(artifact.ContentType)", Page, StringComparison.Ordinal);
        Assert.Contains("piqDownload.save", Page, StringComparison.Ordinal);
        Assert.Contains("previewCharacters = 32_768", Page, StringComparison.Ordinal);
    }

    private static string Page => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm", "Pages", "OpportunityDetail.razor"));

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
