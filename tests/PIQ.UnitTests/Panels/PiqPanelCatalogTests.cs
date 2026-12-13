using PIQ.Client.Shared.Panels;

namespace PIQ.UnitTests.Panels;

/// <summary>
/// Pins <c>WAVE-4.17</c>: every main panel has a stable unique key, and the gate composes **nothing** for a panel this build
/// never registered, for a retired panel, or for a draft read by anyone but the administrator.
/// </summary>
public sealed class PiqPanelCatalogTests
{
    [Fact]
    public void EveryPanelCarriesAUniqueNonEmptyKey()
    {
        var keys = PiqPanelCatalog.Registered.Select(panel => panel.Key).ToArray();

        Assert.NotEmpty(keys);
        Assert.All(keys, key => Assert.False(string.IsNullOrWhiteSpace(key)));
        Assert.Equal(keys.Length, keys.Distinct(StringComparer.Ordinal).Count());
        Assert.All(PiqPanelCatalog.Registered, panel =>
        {
            Assert.Contains('.', panel.Key);
            Assert.StartsWith(panel.Area, panel.Key, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData("dashboard.moif-radar", "Visible", false, true)]
    [InlineData("dashboard.moif-radar", "Draft", true, true)]
    [InlineData("dashboard.moif-radar", "Draft", false, false)]
    [InlineData("dashboard.moif-radar", "Retired", true, false)]
    [InlineData("dashboard.moif-radar", "", true, true)]
    [InlineData("not.registered", "Visible", true, false)]
    [InlineData(null, "Visible", true, false)]
    public void TheGateFailsClosed(string? key, string? state, bool isAdministrator, bool renderable)
    {
        Assert.Equal(renderable, PiqPanelCatalog.IsRenderable(key, state, isAdministrator));
    }

    [Fact]
    public void AnUnregisteredKeyResolvesToNothing()
    {
        // "No panel should be instanced ever unless it was properly registered and is active": there is no descriptor to
        // compose with, so there is nothing to render — the check is not a table lookup that a page may skip.
        Assert.Null(PiqPanelCatalog.Find("valuation.board.not-a-panel"));
        Assert.Null(PiqPanelCatalog.Find(null));
        Assert.Null(PiqPanelCatalog.Find("  "));
        Assert.NotNull(PiqPanelCatalog.Find("opportunities.fill-schedule"));
    }

    [Fact]
    public void ARetiredPanelIsOfferedNowhereEvenToTheAdministrator()
    {
        Assert.False(PiqPanelCatalog.IsRenderable("valuation.board", "Retired", isAdministrator: true));
        Assert.False(PiqPanelCatalog.IsRenderable("valuation.board", "Retired", isAdministrator: false));
    }
}
