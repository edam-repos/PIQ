using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Guards WI-0022's acceptance criteria: the lifecycle is a sequence, not a suggestion. Forward moves are
/// allowed, skipping states is refused, retirement is reachable from every state and is terminal.
/// </summary>
public sealed class ThesisLifecycleTransitionsTests
{
    [Fact]
    public void ForwardSequence_IsAllowedStepByStep()
    {
        Assert.True(ThesisLifecycleTransitions.IsAllowed(
            ThesisLifecycleState.Created, ThesisLifecycleState.Validated));
        Assert.True(ThesisLifecycleTransitions.IsAllowed(
            ThesisLifecycleState.Validated, ThesisLifecycleState.Monitored));
        Assert.True(ThesisLifecycleTransitions.IsAllowed(
            ThesisLifecycleState.Monitored, ThesisLifecycleState.Challenged));
        Assert.True(ThesisLifecycleTransitions.IsAllowed(
            ThesisLifecycleState.Challenged, ThesisLifecycleState.Adjusted));
        Assert.True(ThesisLifecycleTransitions.IsAllowed(
            ThesisLifecycleState.Adjusted, ThesisLifecycleState.Monitored));
    }

    [Theory]
    [InlineData(ThesisLifecycleState.Created, ThesisLifecycleState.Monitored)]
    [InlineData(ThesisLifecycleState.Created, ThesisLifecycleState.Challenged)]
    [InlineData(ThesisLifecycleState.Validated, ThesisLifecycleState.Adjusted)]
    [InlineData(ThesisLifecycleState.Monitored, ThesisLifecycleState.Adjusted)]
    [InlineData(ThesisLifecycleState.Validated, ThesisLifecycleState.Created)]
    [InlineData(ThesisLifecycleState.Monitored, ThesisLifecycleState.Validated)]
    public void SkippingAState_IsRefused(ThesisLifecycleState from, ThesisLifecycleState to)
    {
        Assert.False(ThesisLifecycleTransitions.IsAllowed(from, to));
    }

    [Fact]
    public void Retirement_IsReachableFromEveryLiveState()
    {
        var liveStates = new[]
        {
            ThesisLifecycleState.Created,
            ThesisLifecycleState.Validated,
            ThesisLifecycleState.Monitored,
            ThesisLifecycleState.Challenged,
            ThesisLifecycleState.Adjusted,
        };

        Assert.All(
            liveStates,
            state => Assert.True(ThesisLifecycleTransitions.IsAllowed(state, ThesisLifecycleState.Retired)));
    }

    [Fact]
    public void Retired_IsTerminal()
    {
        foreach (var target in Enum.GetValues<ThesisLifecycleState>())
        {
            Assert.False(ThesisLifecycleTransitions.IsAllowed(ThesisLifecycleState.Retired, target));
        }

        Assert.Empty(ThesisLifecycleTransitions.AllowedFrom(ThesisLifecycleState.Retired));
        Assert.Null(ThesisLifecycleTransitions.NextForwardState(ThesisLifecycleState.Retired));
    }

    [Fact]
    public void AStateNeverTransitionsToItself()
    {
        foreach (var state in Enum.GetValues<ThesisLifecycleState>())
        {
            Assert.False(ThesisLifecycleTransitions.IsAllowed(state, state));
        }
    }

    [Fact]
    public void NextForwardState_WalksThePublishedSequence()
    {
        Assert.Equal(
            ThesisLifecycleState.Validated,
            ThesisLifecycleTransitions.NextForwardState(ThesisLifecycleState.Created));
        Assert.Equal(
            ThesisLifecycleState.Monitored,
            ThesisLifecycleTransitions.NextForwardState(ThesisLifecycleState.Validated));
        Assert.Equal(
            ThesisLifecycleState.Challenged,
            ThesisLifecycleTransitions.NextForwardState(ThesisLifecycleState.Monitored));
        Assert.Equal(
            ThesisLifecycleState.Adjusted,
            ThesisLifecycleTransitions.NextForwardState(ThesisLifecycleState.Challenged));
        Assert.Equal(
            ThesisLifecycleState.Monitored,
            ThesisLifecycleTransitions.NextForwardState(ThesisLifecycleState.Adjusted));
    }

    [Fact]
    public void LifecycleException_NamesWhatIsAllowed()
    {
        var exception = new ThesisLifecycleException(
            ThesisLifecycleState.Created,
            ThesisLifecycleState.Monitored);

        Assert.Equal(ThesisLifecycleState.Created, exception.FromState);
        Assert.Equal(ThesisLifecycleState.Monitored, exception.ToState);
        Assert.Contains("Validated", exception.Message, StringComparison.Ordinal);
    }
}
