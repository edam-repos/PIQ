using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves the scheduler's cross-process lock against the real system of record (<c>WAVE-3.35</c>, <c>WI-0217</c>, <c>DEC-160</c>): a
/// second replica asking for the same job is refused at once, and the lock is released when the run's handle is disposed.
/// </summary>
[Trait("Category", "Integration")]
public sealed class SchedulerJobLockTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence wiring.</param>
    public SchedulerJobLockTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheSameJobCanOnlyBeHeldByOneReplicaAtATime()
    {
        using var scope = _factory.Services.CreateScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var client = new SqlServerSchedulerJobLock(configuration, NullLogger<SqlServerSchedulerJobLock>.Instance);
        var jobId = $"piq-test-{Guid.NewGuid():N}";

        var first = await client.TryAcquireAsync(jobId);
        Assert.NotNull(first);

        // A second replica (its own connection) is refused instead of waiting.
        var second = await client.TryAcquireAsync(jobId);
        Assert.Null(second);

        await first!.DisposeAsync();

        var third = await client.TryAcquireAsync(jobId);
        Assert.NotNull(third);
        await third!.DisposeAsync();
    }
}
