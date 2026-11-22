using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves <c>WI-0045</c>'s state contract: one container holds the selection, a sign-out clears it, and a disposed
/// container stops publishing credentials and events. The last one is the leak the item is about — a disposed shell
/// that still raises <c>Changed</c> re-renders a component the renderer has already released.
/// </summary>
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
