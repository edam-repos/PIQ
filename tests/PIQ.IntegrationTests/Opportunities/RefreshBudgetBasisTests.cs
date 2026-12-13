using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves <c>WI-0256</c> against the real system of record: the refresh budget counts the calls a principal or the scheduler
/// asked for, and not the harness's — the integration suite ingests recorded payloads under the label
/// <c>integration-test</c>, contacting no provider, and counting them made every refresh on a host impossible on any day the
/// suite ran (measured 2026-12-12: <b>1 604</b> such rows against a ten-call allowance). A refusal must also name what
/// consumed the day, because "89 are recorded" is not an actionable sentence.
/// </summary>
/// <remarks>
/// The rows this suite writes are marked with a unique provider id and removed in <c>finally</c>. Only two billable rows
/// exist at any instant, so a refresh running in parallel still finds the day under its limit.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class RefreshBudgetBasisTests : IClassFixture<PiqWebApplicationFactory>
{
    private const string Marker = "piq-budget-basis-test";

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence wiring.</param>
    public RefreshBudgetBasisTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheHarnessRunsDoNotSpendTheDayButAPrincipalsCallDoes()
    {
        var marker = $"{Marker}-{Guid.NewGuid():N}"[..28];
        var billable = $"refresh:{marker}";

        var before = await UsedTodayAsync();

        await SeedAsync(marker, harness: 50, billable: 2, billableJobId: billable);

        try
        {
            var after = await UsedTodayAsync();

            // Fifty harness rows and two real calls: the day moves by exactly the two.
            Assert.Equal(before + 2, after);
        }
        finally
        {
            await RemoveAsync(marker);
        }
    }

    [Fact]
    public async Task ARefusalNamesWhatConsumedTheDayAndLeavesTheHarnessOut()
    {
        var marker = $"{Marker}-{Guid.NewGuid():N}"[..28];
        var billable = $"refresh:{marker}";

        // The day may already hold billable runs from the routes other suites exercised; the assertion is the delta this
        // test adds, never an absolute the rest of the run could change.
        var before = await UsedTodayAsync();

        await SeedAsync(marker, harness: 5, billable: 2, billableJobId: billable);

        try
        {
            var decision = await DecisionAsync(callsPerDay: 1, calls: (int)before + 3);

            Assert.False(decision.Allowed);
            Assert.NotNull(decision.Reason);
            Assert.Contains(billable, decision.Reason);
            Assert.Contains("Harness runs do not count", decision.Reason);
            Assert.DoesNotContain("integration-test", decision.Reason);
            Assert.Equal(before + 2, decision.Day.Used);
        }
        finally
        {
            await RemoveAsync(marker);
        }
    }

    private async Task<long> UsedTodayAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var policy = scope.ServiceProvider.GetRequiredService<IRefreshPolicy>();
        var decision = await policy.DecideAsync(1);

        return decision.Day.Used;
    }

    private async Task<RefreshDecision> DecisionAsync(int callsPerDay, int calls)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Refresh:Subscription"] = "Developer",
                ["Refresh:Tiers:Developer:CallsPerDay"] = callsPerDay.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Refresh:Tiers:Developer:CallsPerMonth"] = "0",
            })
            .Build();

        var policy = new RefreshPolicyService(db, configuration, TimeProvider.System, NullLogger<RefreshPolicyService>.Instance);

        return await policy.DecideAsync(calls);
    }

    private async Task SeedAsync(string marker, int harness, int billable, string billableJobId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
        var now = DateTimeOffset.UtcNow;

        for (var index = 0; index < harness + billable; index++)
        {
            db.ConnectorIngestionRuns.Add(new ConnectorIngestionRun
            {
                RunId = Guid.NewGuid(),
                ProviderId = marker,
                Dataset = "budget-basis",
                Category = DataCategory.MarketData,
                JobId = index < harness ? "integration-test" : billableJobId,
                StartedAt = now,
                CompletedAt = now,
                ItemCount = 0,
                CanonicalRowsWritten = 0,
                SearchDocumentsWritten = 0,
                Outcome = IngestionOutcome.Succeeded,
            });
        }

        await db.SaveChangesAsync();
    }

    private async Task RemoveAsync(string marker)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        await db.ConnectorIngestionRuns
            .Where(run => run.ProviderId == marker)
            .ExecuteDeleteAsync();
    }
}
