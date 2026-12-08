using PIQ.Application.Opportunities;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Opportunities;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Opportunities;

/// <summary>
/// Pins the fill plan (<c>WAVE-3.52</c>, <c>WI-0235</c>): a call the tier cannot pay for is never attempted, a call for data the record
/// already holds is never spent, and the history step shrinks to whatever the budget can still pay instead of failing outright.
/// </summary>
public sealed class FillPlannerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AFullBudgetRunsEveryStep()
    {
        var plan = FillPlanner.Plan("AMZN", Decision(dayRemaining: 10, monthRemaining: 100), Empty, years: 5, Now);

        Assert.All(plan.Steps, step => Assert.Equal(FillStepDecision.Run, step.Decision));
        Assert.Equal(7, plan.PlannedCost);
        Assert.Equal(5, plan.Steps.Single(step => step.Name.StartsWith("history", StringComparison.Ordinal)).Cost);
    }

    [Fact]
    public void ATightBudgetShrinksHistoryRatherThanFailing()
    {
        var plan = FillPlanner.Plan("AMZN", Decision(dayRemaining: 3, monthRemaining: 3), Empty, years: 5, Now);

        Assert.Equal(FillStepDecision.Run, plan.Steps[0].Decision);
        Assert.Equal(FillStepDecision.Run, plan.Steps[1].Decision);

        var history = plan.Steps[2];
        Assert.Equal(FillStepDecision.Run, history.Decision);
        Assert.Equal(1, history.Cost);
        Assert.Contains("reduced to 1 year", history.Reason, StringComparison.Ordinal);
        Assert.Equal(3, plan.PlannedCost);
    }

    [Fact]
    public void ASpentBudgetAttemptsNothingAndNamesTheRenewal()
    {
        var plan = FillPlanner.Plan("AMZN", Decision(dayRemaining: 0, monthRemaining: 0), Empty, years: 5, Now);

        Assert.All(plan.Steps, step => Assert.Equal(FillStepDecision.Defer, step.Decision));
        Assert.Equal(0, plan.PlannedCost);
        Assert.All(plan.Steps, step => Assert.Contains("renews at", step.Reason!, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void AFreshRecordCostsNothing()
    {
        var fresh = new FillDataState(
            BarCount: 1_300,
            NewestBarDate: Now.UtcDateTime.Date,
            StatementPeriods: 8,
            SegmentRows: 12,
            NewsRows: 20,
            FilingCount: 87,
            NewestFilingRecordedAt: Now.AddDays(-1));

        var plan = FillPlanner.Plan("AMZN", Decision(10, 100), fresh, years: 5, Now);

        Assert.All(plan.Steps, step => Assert.Equal(FillStepDecision.SkipFresh, step.Decision));
        Assert.Equal(0, plan.PlannedCost);
        Assert.Contains("at least 5 year", plan.Steps[2].Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnlimitedTierReportsNoCeiling()
    {
        var plan = FillPlanner.Plan("AMZN", Decision(0, 0, unlimited: true), Empty, years: 10, Now);

        Assert.Equal(long.MaxValue, plan.BudgetRemaining);
        Assert.All(plan.Steps, step => Assert.Equal(FillStepDecision.Run, step.Decision));
        Assert.Equal(12, plan.PlannedCost);
    }

    private static readonly FillDataState Empty = new(
        BarCount: 0,
        NewestBarDate: null,
        StatementPeriods: 0,
        SegmentRows: 0,
        NewsRows: 0,
        FilingCount: 0,
        NewestFilingRecordedAt: null);

    private static RefreshDecision Decision(int dayRemaining, int monthRemaining, bool unlimited = false)
    {
        var start = Now.AddDays(-1);
        var next = Now.AddDays(1);
        var policy = new RefreshPolicy(SubscriptionLevel.Developer, IsDefaulted: true, CallsPerDay: 10, CallsPerMonth: 100, Cadence: TimeSpan.FromHours(24));
        var day = new RefreshBudget(start, next, Used: 10 - dayRemaining, Limit: unlimited ? 0 : 10);
        var month = new RefreshBudget(start, next, Used: 100 - monthRemaining, Limit: unlimited ? 0 : 100);

        return new RefreshDecision(dayRemaining > 0 || unlimited, null, policy, day, month);
    }
}
