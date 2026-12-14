using PIQ.AgentEngine;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Bus;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Model;
using PIQ.AgentEngine.Roles;
using PIQ.AgentEngine.Runtime;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins <c>WAVE-6.1</c> (<c>WI-0307</c>): a role may spend its allowance, the next window admits it again, a per-role allowance
/// tightens the default, and a spent budget refuses the turn with a detail instead of queueing it silently.
/// </summary>
public sealed class AgentTurnBudgetTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ARoleSpendsItsAllowanceAndIsThenRefused()
    {
        var budget = new AgentTurnBudget(60, 2, null, TimeProvider.System);

        Assert.True(budget.TryAcquire(PiqAgentRole.Historian, Start));
        Assert.True(budget.TryAcquire(PiqAgentRole.Historian, Start.AddSeconds(1)));
        Assert.False(budget.TryAcquire(PiqAgentRole.Historian, Start.AddSeconds(2)));

        Assert.Contains("2 turn(s) per 60 second(s)", budget.RefusalDetail(PiqAgentRole.Historian), StringComparison.Ordinal);
    }

    [Fact]
    public void TheNextWindowAdmitsAgain()
    {
        var budget = new AgentTurnBudget(60, 1, null, TimeProvider.System);

        Assert.True(budget.TryAcquire(PiqAgentRole.Historian, Start));
        Assert.False(budget.TryAcquire(PiqAgentRole.Historian, Start.AddSeconds(59)));
        Assert.True(budget.TryAcquire(PiqAgentRole.Historian, Start.AddSeconds(60)));
    }

    [Fact]
    public void AWindowsArePerRole()
    {
        var budget = new AgentTurnBudget(60, 1, new Dictionary<PiqAgentRole, int>(), TimeProvider.System);

        Assert.True(budget.TryAcquire(PiqAgentRole.Historian, Start));
        Assert.False(budget.TryAcquire(PiqAgentRole.Historian, Start));
        Assert.True(budget.TryAcquire(PiqAgentRole.RiskAnalyst, Start));
    }

    [Fact]
    public void ARoleAllowanceTightensTheDefaultAndAWindowOfZeroIsRejected()
    {
        var budget = new AgentTurnBudget(
            60,
            5,
            new Dictionary<PiqAgentRole, int> { [PiqAgentRole.Historian] = 1 },
            TimeProvider.System);

        Assert.Equal(1, budget.AllowanceFor(PiqAgentRole.Historian));
        Assert.Equal(5, budget.AllowanceFor(PiqAgentRole.RiskAnalyst));

        Assert.Throws<ArgumentOutOfRangeException>(() => new AgentTurnBudget(0, 5, null, TimeProvider.System));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AgentTurnBudget(60, 0, null, TimeProvider.System));
    }

    [Fact]
    public async Task ASpentBudgetRefusesTheTurnWithItsDetail()
    {
        var options = new AgentOptions { Enabled = true };
        var sink = new InMemoryAgentTurnAuditSink();
        var executor = new AgentTurnExecutor(
            new DeterministicAgentModelClient(),
            sink,
            options,
            AgentRoleCatalog.Default,
            TimeProvider.System,
            new AgentTurnBudget(60, 1, null, TimeProvider.System));

        var request = AgentMessageEnvelope.Request(
            PiqAgentRole.Historian,
            PiqAgentRole.OpportunityAnalyst,
            Guid.NewGuid(),
            "Explain the recorded composite.",
            string.Empty);

        var first = await executor.ExecuteAsync(request);
        var second = await executor.ExecuteAsync(request);

        Assert.True(first.Record.IsCompleted);
        Assert.Equal(AgentTurnOutcome.Refused, second.Record.Outcome);
        Assert.Contains("budget", second.Record.Detail, StringComparison.OrdinalIgnoreCase);
        Assert.Null(second.Response);
        Assert.Equal(2, sink.Records.Count);
    }
}
