using System.Reflection;
using Hangfire;
using PIQ.Application.Scheduling;
using PIQ.WebAPI.Scheduling;

namespace PIQ.UnitTests.Scheduling;

/// <summary>
/// Pins the multi-replica guard (<c>WAVE-3.30</c>, <c>WI-0160</c>, <c>DEC-155</c>): every entry point Hangfire invokes carries
/// <see cref="DisableConcurrentExecutionAttribute"/>, so N job servers cannot run the same recurring job at the same time, and the
/// six recurring ids stay distinct so registration is idempotent rather than additive.
/// </summary>
public sealed class SchedulingGuardTests
{
    [Fact]
    public void EveryScheduledEntryPointCarriesTheConcurrentExecutionGuard()
    {
        var methods = typeof(PiqScheduledJobs)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.Name.StartsWith("Run", StringComparison.Ordinal))
            .ToArray();

        Assert.Equal(7, methods.Length);

        foreach (var method in methods)
        {
            var attribute = method.GetCustomAttribute<DisableConcurrentExecutionAttribute>();

            Assert.True(
                attribute is not null,
                $"{nameof(PiqScheduledJobs)}.{method.Name} must carry [DisableConcurrentExecution] so replicas cannot run it twice.");
        }
    }

    [Fact]
    public void TheRecurringJobIdsAreDistinctSoRegistrationIsIdempotent()
    {
        var ids = new[]
        {
            PiqRecurringJobIds.MarketDataHourly,
            PiqRecurringJobIds.NewsHourly,
            PiqRecurringJobIds.EndOfDayIndexing,
            PiqRecurringJobIds.ConnectorAuditWeekly,
            PiqRecurringJobIds.MemoryMaintenanceMonthly,
            PiqRecurringJobIds.ThesisHealthWeekly,
        };

        Assert.Equal(ids.Length, ids.Distinct(StringComparer.Ordinal).Count());
        Assert.All(ids, id => Assert.Contains("piq-", id, StringComparison.Ordinal));
    }
}
