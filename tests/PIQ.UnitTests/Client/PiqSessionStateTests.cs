using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves <c>WI-0045</c>'s state contract: one container holds the selection, a sign-out clears it, and a disposed
/// container stops publishing credentials and events. The last one is the leak the item is about — a disposed shell
/// that still raises <c>Changed</c> re-renders a component the renderer has already released.
/// </summary>
/// <remarks>
/// <c>WI-0100</c> adds the other half of the contract (<c>DEC-074</c>, <c>DEC-075</c>): a selection publishes once per
/// <b>real</b> change and never for a repeat, because a page that selects the opportunity it just loaded was scheduling
/// its own next load. The four original facts are unchanged by that fix.
/// </remarks>
public sealed class PiqSessionStateTests
{
    [Fact]
    public void SelectingAnOpportunityPublishesItOnce()
    {
        var credentials = new PiqCredentials();
        var container = new PiqSessionState(credentials);
        var changes = 0;
        container.Changed += () => changes++;

        var opportunityId = Guid.NewGuid();
        container.SelectOpportunity(opportunityId, "PIQX");

        Assert.Equal(opportunityId, container.SelectedOpportunityId);
        Assert.Equal("PIQX", container.SelectedSymbol);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void SigningOutClearsTheSelectionAndTheCredentials()
    {
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var container = new PiqSessionState(credentials);
        container.SelectOpportunity(Guid.NewGuid(), "PIQX");

        container.SignOut();

        Assert.False(credentials.IsSignedIn);
        Assert.Null(container.SelectedOpportunityId);
        Assert.Null(container.SelectedSymbol);
    }

    [Fact]
    public void ADisposedContainerHoldsNoTokenAndPublishesNothing()
    {
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var container = new PiqSessionState(credentials);
        var changes = 0;
        container.Changed += () => changes++;

        container.Dispose();

        Assert.True(container.IsDisposed);
        Assert.False(credentials.IsSignedIn);

        // Both routes into the container are inert afterwards: a selection and a credential change raise nothing.
        container.SelectOpportunity(Guid.NewGuid(), "PIQX");
        credentials.Remember("app-token", "another-token", "Development Analyst", Array.Empty<string>());

        Assert.Null(container.SelectedOpportunityId);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void RepeatingTheSameSelectionPublishesNothing()
    {
        var container = new PiqSessionState(new PiqCredentials());
        var changes = 0;
        container.Changed += () => changes++;

        var opportunityId = Guid.NewGuid();
        container.SelectOpportunity(opportunityId, "PIQX");
        container.SelectOpportunity(opportunityId, "PIQX");
        container.SelectOpportunity(opportunityId, "PIQX");

        // The defect WI-0100 describes: the second call used to publish, and a page subscribed to Changed answered it
        // by selecting again. One real change, one event, whichever component made the call.
        Assert.Equal(1, changes);
        Assert.Equal(opportunityId, container.SelectedOpportunityId);
        Assert.Equal("PIQX", container.SelectedSymbol);
    }

    [Fact]
    public void ARenamedSymbolWithTheSameIdentifierIsARealChange()
    {
        var container = new PiqSessionState(new PiqCredentials());
        var changes = 0;
        container.Changed += () => changes++;

        var opportunityId = Guid.NewGuid();
        container.SelectOpportunity(opportunityId, "PIQX");
        container.SelectOpportunity(opportunityId, "PIQX.N");

        // The identifier alone is not the selection: the drawer and the breadcrumbs show the symbol (DEC-075).
        Assert.Equal(2, changes);
        Assert.Equal("PIQX.N", container.SelectedSymbol);
    }

    [Fact]
    public void ADifferentIdentifierIsARealChange()
    {
        var container = new PiqSessionState(new PiqCredentials());
        var changes = 0;
        container.Changed += () => changes++;

        container.SelectOpportunity(Guid.NewGuid(), "PIQX");
        container.SelectOpportunity(Guid.NewGuid(), "PIQY");

        Assert.Equal(2, changes);
    }

    [Fact]
    public void ClearingAnEmptySelectionAndABlankSymbolPublishNothingNew()
    {
        var container = new PiqSessionState(new PiqCredentials());
        var changes = 0;
        container.Changed += () => changes++;

        // Clearing a selection that was never made is not a change, and a blank symbol is stored as the same absence a
        // null one is: neither may redraw the shell.
        container.SelectOpportunity(null);
        Assert.Equal(0, changes);

        var opportunityId = Guid.NewGuid();
        container.SelectOpportunity(opportunityId, "  ");
        Assert.Equal(1, changes);
        Assert.Null(container.SelectedSymbol);

        container.SelectOpportunity(opportunityId, null);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void APageThatSelectsWhatItLoadedLoadsOnceMoreAndStops()
    {
        var container = new PiqSessionState(new PiqCredentials());
        var loads = 0;
        var opportunityId = Guid.NewGuid();

        // The shape of Pages/OpportunityDetail.razor, which is the defect WI-0100 describes: the page subscribes to
        // Changed and, after every load, selects the opportunity it just read. Before the fix each load published a
        // change and scheduled the next one — unbounded. With the container publishing only real changes the second
        // load publishes nothing, so the page settles after one extra read.
        void Load()
        {
            loads++;
            container.SelectOpportunity(opportunityId, "PIQX");
        }

        container.Changed += Load;
        Load();

        Assert.Equal(2, loads);
    }

    [Fact]
    public void ACredentialChangeReachesTheContainer()
    {
        var credentials = new PiqCredentials();
        var container = new PiqSessionState(credentials);
        var changes = 0;
        container.Changed += () => changes++;

        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());

        Assert.Equal(1, changes);
        Assert.True(container.Credentials.IsSignedIn);
    }
}
