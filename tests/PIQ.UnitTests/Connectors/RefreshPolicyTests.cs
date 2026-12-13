using Microsoft.Extensions.Configuration;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;
using PIQ.Infrastructure.Persistence;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// Pins the refresh policy rules (<c>WI-0212</c>, <c>DEC-154</c>): a host that says nothing about its subscription behaves like
/// the free tier, an unrecognised tier does the same rather than failing, and configuration may raise the limits of the tier it
/// names. The budget arithmetic is pinned too, because a refusal must name a real window.
/// </summary>
public sealed class RefreshPolicyTests
{
    [Fact]
    public void AnAbsentSubscriptionFallsBackToTheFreeTier()
    {
        var policy = RefreshPolicyService.Resolve(Configuration(new Dictionary<string, string?>()));

        Assert.Equal(SubscriptionLevel.Developer, policy.Subscription);
        Assert.True(policy.IsDefaulted);
        Assert.Equal(10, policy.CallsPerDay);
        Assert.Equal(100, policy.CallsPerMonth);
        Assert.Equal(TimeSpan.FromHours(24), policy.Cadence);
    }

    [Fact]
    public void AnUnrecognisedSubscriptionFallsBackToTheFreeTierRatherThanFailing()
    {
        var policy = RefreshPolicyService.Resolve(Configuration(new Dictionary<string, string?>
        {
            ["Refresh:Subscription"] = "Platinum",
        }));

        Assert.Equal(SubscriptionLevel.Developer, policy.Subscription);
        Assert.True(policy.IsDefaulted);
    }

    [Fact]
    public void AConfiguredTierRaisesTheLimitsAndShortensTheCadence()
    {
        var policy = RefreshPolicyService.Resolve(Configuration(new Dictionary<string, string?>
        {
            ["Refresh:Subscription"] = "professional",
        }));

        Assert.Equal(SubscriptionLevel.Professional, policy.Subscription);
        Assert.False(policy.IsDefaulted);
        Assert.Equal(500, policy.CallsPerDay);
        Assert.Equal(5_000, policy.CallsPerMonth);
        Assert.Equal(TimeSpan.FromHours(1), policy.Cadence);
    }

    [Fact]
    public void ConfigurationMayOverrideTheTierItNames()
    {
        var policy = RefreshPolicyService.Resolve(Configuration(new Dictionary<string, string?>
        {
            ["Refresh:Subscription"] = "Developer",
            ["Refresh:Tiers:Developer:CallsPerDay"] = "42",
            ["Refresh:Tiers:Developer:CadenceHours"] = "6",
        }));

        Assert.Equal(42, policy.CallsPerDay);
        Assert.Equal(TimeSpan.FromHours(6), policy.Cadence);
    }

    [Fact]
    public void ABudgetReportsWhatRemainsAndTreatsZeroAsUnlimited()
    {
        var start = new DateTimeOffset(2026, 12, 6, 0, 0, 0, TimeSpan.Zero);

        Assert.Equal(7, new RefreshBudget(start, start.AddDays(1), 3, 10).Remaining);
        Assert.Equal(0, new RefreshBudget(start, start.AddDays(1), 12, 10).Remaining);
        Assert.Equal(long.MaxValue, new RefreshBudget(start, start.AddDays(1), 12, 0).Remaining);
    }

    [Theory]
    [InlineData("integration-test", false)]
    [InlineData("smoke-test", false)]
    [InlineData("render-fixture", false)]
    [InlineData("seed", false)]
    [InlineData("refresh:Development Portfolio Manager", true)]
    [InlineData("backfill:Development Administrator", true)]
    [InlineData("scheduler:tier-refresh", true)]
    [InlineData(null, true)]
    [InlineData("", true)]
    public void AHarnessRunIsNotATierCallAndAnUnlabelledOneIs(string? jobId, bool billable)
    {
        // WI-0256: the harness ingests recorded payloads, so it spends no subscription quota; a run nobody labelled is
        // still a call, and is counted rather than excused.
        Assert.Equal(billable, RefreshPolicyService.IsBillableCall(jobId));
    }

    private static IConfiguration Configuration(IReadOnlyDictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
