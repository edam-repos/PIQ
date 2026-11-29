using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the capability gate on the archive action (<c>WAVE-3.21</c> refinement): the page asks its own session whether the
/// principal holds <c>Opportunity.Update</c>, offers Archive/Restore only when it does, and says which capability is
/// missing instead of showing a control the server will refuse. That is the defect the lead hit — an analyst's click was
/// refused and the row stayed, which reads as "archiving is broken".
/// </summary>
public sealed class OpportunityArchiveUiTests
{
    private static readonly string Opportunities = File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm", "Pages", "Opportunities.razor"));

    [Fact]
    public void TheCapabilityIsNamedOnceInTheClient()
    {
        Assert.Equal("Opportunity.Update", PiqClientCapabilities.OpportunityUpdate);
        Assert.Equal("Opportunity.Read", PiqClientCapabilities.OpportunityRead);
        Assert.Contains("PiqClientCapabilities.OpportunityUpdate", Opportunities, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePageAsksTheSessionForTheCapabilityBeforeOfferingTheAction()
    {
        // The token carries the capability, so the page can answer the question itself instead of discovering it as a 403.
        Assert.Contains("Session.Credentials.Can(PiqClientCapabilities.OpportunityUpdate)", Opportunities, StringComparison.Ordinal);
        Assert.Contains("private bool CanChangeTracking =>", Opportunities, StringComparison.Ordinal);
    }

    [Fact]
    public void TheActionIsInsideTheCapabilityCheckAndTheAlternativeIsNamed()
    {
        var guard = Opportunities.IndexOf("@if (CanChangeTracking)", StringComparison.Ordinal);
        var archive = Opportunities.IndexOf("data-action=\"archive\"", StringComparison.Ordinal);
        var restore = Opportunities.IndexOf("data-action=\"restore\"", StringComparison.Ordinal);
        var readOnly = Opportunities.IndexOf("Read only", StringComparison.Ordinal);

        Assert.True(guard >= 0, "The page must gate the action on the capability.");
        Assert.True(archive > guard && restore > guard, "Both archive and restore must sit inside the capability check.");
        Assert.True(readOnly > archive, "A principal without the capability must be told, in place of the action.");

        // The explanation names the capability rather than saying "not allowed".
        Assert.Contains("piq-archive-readonly", Opportunities, StringComparison.Ordinal);
        Assert.Contains("archiving and restoring a ticker need", Opportunities, StringComparison.Ordinal);
        Assert.Contains("<code>Opportunity.Update</code>", Opportunities, StringComparison.Ordinal);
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
