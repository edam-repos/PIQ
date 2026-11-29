using PIQ.Application.Opportunities;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the onboarding request rules (<c>WAVE-3.19</c>, <c>DEC-144</c>): the symbol is normalised the one way, and the
/// shape check refuses only what no provider could resolve — the provider remains the authority on whether a ticker
/// exists.
/// </summary>
public sealed class OpportunityOnboardingTests
{
    [Theory]
    [InlineData(" aapl ", "AAPL")]
    [InlineData("Brk.B", "BRK.B")]
    [InlineData("^GSPC", "^GSPC")]
    [InlineData("", "")]
    [InlineData(null, "")]
    [InlineData("   ", "")]
    public void TheSymbolIsTrimmedAndUpperCased(string? typed, string expected) =>
        Assert.Equal(expected, OpportunityOnboardingService.Normalise(typed));

    [Theory]
    [InlineData("AAPL", true)]
    [InlineData("BRK.B", true)]
    [InlineData("^GSPC", true)]
    [InlineData("RDS-A", true)]
    [InlineData("", false)]
    [InlineData("AAPL US", false)]
    [InlineData("AAPL;DROP", false)]
    [InlineData("ABCDEFGHIJKLMNOPQ", false)]
    public void TheShapeCheckRefusesOnlyWhatNoProviderCouldResolve(string symbol, bool plausible) =>
        Assert.Equal(plausible, OpportunityOnboardingService.IsPlausible(symbol));
}
