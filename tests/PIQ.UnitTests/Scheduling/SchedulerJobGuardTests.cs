using Microsoft.Extensions.Logging.Abstractions;
using PIQ.Application.Scheduling;
using PIQ.Domain.Interfaces;

namespace PIQ.UnitTests.Scheduling;

/// <summary>
/// Pins the replica guard (<c>WAVE-3.35</c>, <c>WI-0217</c>, <c>DEC-160</c>): a replica that wins the cross-process lock does the work,
/// and a replica that loses it does none and says so. The probe that falsified the previous guard can verify this one by timing two
/// runs; these facts pin the decision the guard makes.
/// </summary>
public sealed class SchedulerJobGuardTests
{
    [Fact]
    public async Task AReplicaThatWinsTheLockRunsTheJob()
    {
        var executed = false;
        var guard = new SchedulerJobGuard(new StubLock(acquired: true), NullLogger<SchedulerJobGuard>.Instance);

        var result = await guard.RunAsync(
            "piq-test-job",
            () =>
            {
                executed = true;
                return Task.FromResult("ran");
            },
            _ => "skipped");

        Assert.True(executed);
        Assert.Equal("ran", result);
    }

    [Fact]
    public async Task AReplicaThatLosesTheLockDoesNoWorkAndSaysSo()
    {
        var executed = false;
        var guard = new SchedulerJobGuard(new StubLock(acquired: false), NullLogger<SchedulerJobGuard>.Instance);

        var result = await guard.RunAsync(
            "piq-test-job",
            () =>
            {
                executed = true;
                return Task.FromResult("ran");
            },
            reason => reason);

        Assert.False(executed);
        Assert.Contains("Another replica is running 'piq-test-job'", result, StringComparison.Ordinal);
        Assert.Contains("skipped", result, StringComparison.Ordinal);
    }

    private sealed class StubLock(bool acquired) : ISchedulerJobLock
    {
        public Task<IAsyncDisposable?> TryAcquireAsync(string resource, CancellationToken cancellationToken = default) =>
            Task.FromResult(acquired ? (IAsyncDisposable?)new Held() : null);

        private sealed class Held : IAsyncDisposable
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
