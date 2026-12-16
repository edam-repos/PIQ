using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-6.14</c> (<c>WI-0341</c>, <c>DEC-198</c>): the provisional default the pass records is a valid assumption draft — the
/// form's starting values — and its reason says what it is.
/// </summary>
public sealed class ValuationPassDefaultsTests
{
    [Fact]
    public void TheProvisionalDefaultIsAValidDraftAndSaysWhatItIs()
    {
        var draft = ValuationPassService.PlatformDefaults();
        var validation = ValuationAssumptionRules.Validate(draft);

        Assert.True(validation.IsAccepted, validation.Problem);
        Assert.Equal(3, draft.Scenarios!.Count);
        Assert.Empty(draft.Peers!);
        Assert.Contains("provisional default", draft.Reason!, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("not a recommendation", draft.Reason!, StringComparison.OrdinalIgnoreCase);
    }
}
