using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Opportunities;

/// <summary>
/// Pins <c>WI-0265</c>: one rule decides whether an opportunity is a security a reader may be shown — not the platform
/// fixture, a symbol shaped like a ticker, and an identity that resolved to an exchange — and the translated form the
/// repository queries with agrees with the in-memory form the by-id reads use, case for case.
/// </summary>
public sealed class OpportunityVisibilityTests
{
    [Theory]
    [InlineData("AAPL", "NASDAQ", true)]
    [InlineData("NEWCO", "NYSE", true)]
    [InlineData("ABCDEFGHIJKL", "NYSE", true)]
    [InlineData("SMOKE-ZZ", "NASDAQ", false)]
    [InlineData("SMOKE", "NASDAQ", false)]
    [InlineData("SEC PRESS RELEASES", "", false)]
    [InlineData("UNKNOWN", "", false)]
    [InlineData("AAPL", "", false)]
    [InlineData("ABCDEFGHIJKLM", "NYSE", false)]
    [InlineData("", "NYSE", false)]
    [InlineData(null, "NYSE", false)]
    public void TheRuleDecidesEachCase(string? symbol, string? exchange, bool visible)
    {
        var identity = new SecurityIdentity { Symbol = symbol ?? string.Empty, Exchange = exchange ?? string.Empty };

        Assert.Equal(visible, OpportunityVisibility.IsVisible(identity));
        Assert.Equal(visible, OpportunityVisibility.Ineligibility(identity) is null);
    }

    [Fact]
    public void TheTranslatedFormAgreesWithTheInMemoryOneCaseForCase()
    {
        // The repository cannot execute a method, so the rule also exists as an expression. This is what keeps one rule
        // from becoming two: every case is run through both forms and they must answer the same.
        var cases = new[]
        {
            ("AAPL", "NASDAQ"),
            ("NEWCO", "NYSE"),
            ("SMOKE-ZZ", "NASDAQ"),
            ("SEC PRESS RELEASES", ""),
            ("UNKNOWN", ""),
            ("ABCDEFGHIJKLM", "NYSE"),
            ("", "NYSE"),
        };

        var items = cases
            .Select(entry => new OpportunityItem
            {
                Identity = new SecurityIdentity { Symbol = entry.Item1, Exchange = entry.Item2 },
            })
            .ToArray();

        var translated = items.AsQueryable().Where(OpportunityVisibility.Visible).ToArray();
        var expected = items.Where(item => OpportunityVisibility.IsVisible(item.Identity)).ToArray();

        Assert.Equal(expected.Length, translated.Length);
        Assert.All(translated, item => Assert.Contains(item, expected));
    }

    [Fact]
    public void ATickerWithNoHistoryIsVisibleBecauseAnAbsentSeriesIsNotAnAbsentSecurity()
    {
        // The rule reads the identity, never the bars: a brand-new row whose exchange resolved is exactly what a reader
        // is waiting for.
        var identity = new SecurityIdentity { Symbol = "NVDA2", Exchange = "NASDAQ" };

        Assert.True(OpportunityVisibility.IsVisible(identity));
        Assert.Null(OpportunityVisibility.Ineligibility(identity));
    }
}
