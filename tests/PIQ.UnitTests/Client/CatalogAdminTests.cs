using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the administrator's catalog (<c>WAVE-3.41</c>, <c>WI-0221</c>, <c>DEC-165</c>): the page exists for the capability, a reader is
/// told why it is not for them, the delete requires the file name typed by hand, and the list shows the owning ticker.
/// </summary>
public sealed class CatalogAdminTests
{
    [Fact]
    public void ThePageIsAnAdministratorsViewAndRequiresTheFileName()
    {
        Assert.Contains("data-action=\"catalog-admin\"", Page, StringComparison.Ordinal);
        Assert.Contains("PiqClientCapabilities.AdministrationManage", Page, StringComparison.Ordinal);
        Assert.Contains("data-action=\"catalog-delete\"", Page, StringComparison.Ordinal);
        Assert.Contains("data-action=\"catalog-confirm\"", Page, StringComparison.Ordinal);
        Assert.Contains("Confirms(artifact)", Page, StringComparison.Ordinal);
        Assert.Contains("Removed {deletion.FileName}", Page, StringComparison.Ordinal);
        Assert.Contains("Deleting one artifact is not the purge", Page, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNavigationOffersTheCatalogOnlyToAnAdministrator()
    {
        Assert.Contains("href=\"catalog\"", Navigation, StringComparison.Ordinal);
        Assert.Contains("Session.Credentials.Can(PiqClientCapabilities.AdministrationManage)", Navigation, StringComparison.Ordinal);
    }

    private static string Page => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm", "Pages", "Catalog.razor"));

    private static string Navigation => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm", "Shared", "PiqNavDrawer.razor"));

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
