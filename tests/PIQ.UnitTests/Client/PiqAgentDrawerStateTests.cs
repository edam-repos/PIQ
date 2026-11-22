using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves the drawer state the dashboard's zone 6 asks for (<c>WI-0036</c>, <c>DEC-065</c>): one event per real change,
/// no event when nothing changed, and a disposed container that neither opens nor publishes — the same discipline
/// <c>WI-0045</c> set for the session container.
/// </summary>
public sealed class PiqAgentDrawerStateTests
{
    [Fact]
    public void OpeningAndClosingPublishOncePerChange()
    {
        using var drawer = new PiqAgentDrawerState();
        var published = 0;

        drawer.Changed += () => published++;

        drawer.Open();
        drawer.Open();
        drawer.Close();
        drawer.Toggle();

        Assert.Equal(3, published);
        Assert.True(drawer.IsOpen);
    }

    [Fact]
    public void ClosingAnAlreadyClosedDrawerPublishesNothing()
    {
        using var drawer = new PiqAgentDrawerState();
        var published = 0;

        drawer.Changed += () => published++;

        drawer.Close();
        drawer.Toggle();
        drawer.Toggle();

        Assert.Equal(2, published);
        Assert.False(drawer.IsOpen);
    }

    [Fact]
    public void ADisposedDrawerOpensForNobodyAndPublishesNothing()
    {
        var drawer = new PiqAgentDrawerState();
        var published = 0;

        drawer.Changed += () => published++;
        drawer.Open();

        drawer.Dispose();
        drawer.Open();
        drawer.Toggle();

        Assert.True(drawer.IsDisposed);
        Assert.False(drawer.IsOpen);
        Assert.Equal(1, published);
    }
}
