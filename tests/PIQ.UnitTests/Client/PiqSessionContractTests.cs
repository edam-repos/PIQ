using System.Text.Json;
using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the session the client keeps between page loads (<c>WAVE-3.8</c>, <c>DEC-128</c>): a record that round-trips
/// through the same JSON the wire uses, that is used only while its bearer token is live, and whose expiry the
/// credential store honours. A refresh is supposed to keep the analyst signed in — and a stale or half-written record is
/// supposed to end the session rather than hand out a token the platform will refuse.
/// </summary>
public sealed class PiqSessionContractTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AStoredSessionRoundTripsThroughTheWireJson()
    {
        var session = new PiqStoredSession(
            "application-token",
            "access-token",
            "Development Analyst",
            ["Opportunity.Read", "Analytics.Execute"],
            Now.AddDays(30));

        var json = JsonSerializer.Serialize(session, PiqClientJson.Options);
        var restored = JsonSerializer.Deserialize<PiqStoredSession>(json, PiqClientJson.Options);

        Assert.NotNull(restored);
        Assert.Equal(session.ApplicationToken, restored.ApplicationToken);
        Assert.Equal(session.AccessToken, restored.AccessToken);
        Assert.Equal("Development Analyst", restored.DisplayName);
        Assert.Equal(session.Capabilities, restored.Capabilities);
        Assert.Equal(session.ExpiresOnUtc, restored.ExpiresOnUtc);
        Assert.Equal(PiqStoredSession.CurrentVersion, restored.Version);

        // The wire uses camelCase, so a record stays readable in the browser's storage without a second contract.
        Assert.Contains("\"applicationToken\"", json, StringComparison.Ordinal);
        Assert.Contains("\"expiresOnUtc\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void ARecordIsUsedOnlyBeforeItsExpiry()
    {
        var session = new PiqStoredSession("app", "access", "Analyst", [], Now.AddMinutes(1));

        Assert.True(session.IsUsable(Now));
        Assert.False(session.IsUsable(Now.AddMinutes(2)));

        // The boundary is a refusal: a token that expires now is not a token to use.
        Assert.False(session.IsUsable(Now.AddMinutes(1)));
    }

    [Fact]
    public void ARecordWithoutBothTokensOrFromAnotherShapeIsNotUsable()
    {
        Assert.False(new PiqStoredSession("", "access", "Analyst", [], Now.AddDays(1)).IsUsable(Now));
        Assert.False(new PiqStoredSession("app", "   ", "Analyst", [], Now.AddDays(1)).IsUsable(Now));

        var otherShape = new PiqStoredSession("app", "access", "Analyst", [], Now.AddDays(1)) { Version = 99 };
        Assert.False(otherShape.IsUsable(Now));
    }

    [Fact]
    public void TheCredentialStoreTreatsAnExpiredTokenAsSignedOut()
    {
        var credentials = new PiqCredentials();

        credentials.Remember("app", "access", "Analyst", ["Opportunity.Read"], Now.AddSeconds(-1));

        Assert.False(credentials.IsExpired == false);
        Assert.False(credentials.IsSignedIn);
        Assert.True(credentials.IsExpired);

        // Signing out clears the expiry with the tokens, so a later session cannot inherit one.
        credentials.Forget();
        Assert.Null(credentials.ExpiresOnUtc);
        Assert.False(credentials.IsSignedIn);
    }

    [Fact]
    public void AFreshSessionIsSignedInUntilItsReportedExpiry()
    {
        var credentials = new PiqCredentials();

        credentials.Remember("app", "access", "Analyst", ["Opportunity.Read"], DateTimeOffset.UtcNow.AddDays(30));

        Assert.True(credentials.IsSignedIn);
        Assert.False(credentials.IsExpired);
        Assert.True(credentials.Can("Opportunity.Read"));
    }

    [Fact]
    public void TheSessionAnnouncesCredentialChangesSoTheShellCanRepaint()
    {
        var credentials = new PiqCredentials();
        using var session = new PiqSessionState(credentials);
        var changes = 0;
        session.Changed += () => changes++;

        credentials.Remember("app", "access", "Analyst", ["Opportunity.Read"], DateTimeOffset.UtcNow.AddDays(1));
        Assert.Equal(1, changes);

        credentials.Forget();
        Assert.Equal(2, changes);
    }

    [Fact]
    public void TheBannerSubscribesToTheSessionItDisplaysAndDisposesTheSubscription()
    {
        var component = File.ReadAllText(Path.Combine(ClientRoot, "Shared", "PiqTopAppBar.razor"));

        // The banner is where "Not signed in" lives. A sign-in replaces the page and navigates; the shell around it only
        // repaints if it is subscribed (WAVE-3.9, the "admin signs in and stays Not signed in" report).
        Assert.Contains("@implements IDisposable", component, StringComparison.Ordinal);
        Assert.Contains("Session.Changed += OnSessionChanged", component, StringComparison.Ordinal);
        Assert.Contains("Session.Changed -= OnSessionChanged", component, StringComparison.Ordinal);
        Assert.Contains("InvokeAsync(", component, StringComparison.Ordinal);
        Assert.Contains("StateHasChanged()", component, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDrawerDoesNotDuplicateTheSignInAction()
    {
        var drawer = File.ReadAllText(Path.Combine(ClientRoot, "Shared", "PiqNavDrawer.razor"));

        // The top banner owns sign-in and sign-out; a second entry in the menu is the same action twice.
        Assert.DoesNotContain("href=\"signin\"", drawer, StringComparison.Ordinal);
    }

    private static string ClientRoot => Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm");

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