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
/// <para>
/// The rows this suite writes are marked with a unique provider id and removed in <c>finally</c>. Only two billable rows
/// exist at any instant, so a refresh running in parallel still finds the day under its limit.
/// </para>
/// <para>
/// <b>The two facts are read on a probe day, not on today.</b> The shared store accumulates a whole day's billable runs from
/// every suite on any day the suite is run more than once, and the refusal names only the three largest labels — so a test that
/// asserted "my label is in the sentence" against the real day failed once three other labels had been counted more times
/// (measured 2026-12-14, <c>WI-0289</c>). Both facts now take a fixed clock (<see cref="ProbeInstant"/>), seed their rows at it,
/// and read the window it defines: the day holds exactly what the test put there, and the arithmetic is the same arithmetic.
/// </para>
/// </remarks>
[Trait("Category", "Integration")]
public sealed class RefreshBudgetBasisTests : IClassFixture<PiqWebApplicationFactory>
{
    private const string Marker = "piq-budget-basis-test";

    /// <summary>The instant both facts read the day's budget on: a fixed future day no other suite writes to.</summary>
    private static readonly DateTimeOffset ProbeInstant = new(2031, 3, 4, 12, 0, 0, TimeSpan.Zero);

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
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
        var decision = await Policy(db).DecideAsync(1);

        return decision.Day.Used;
    }

    private async Task<RefreshDecision> DecisionAsync(int callsPerDay, int calls)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        return await Policy(db, callsPerDay).DecideAsync(calls);
    }

    /// <summary>The production policy over the shared store, reading the probe day rather than today.</summary>
    private static RefreshPolicyService Policy(SqlServerDbContext db, int callsPerDay = 10)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Refresh:Subscription"] = "Developer",
                ["Refresh:Tiers:Developer:CallsPerDay"] = callsPerDay.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Refresh:Tiers:Developer:CallsPerMonth"] = "0",
            })
            .Build();

        return new RefreshPolicyService(
            db,
            configuration,
            new ProbeTimeProvider(ProbeInstant),
            NullLogger<RefreshPolicyService>.Instance);
    }

    private async Task SeedAsync(string marker, int harness, int billable, string billableJobId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        for (var index = 0; index < harness + billable; index++)
        {
            db.ConnectorIngestionRuns.Add(new ConnectorIngestionRun
            {
                RunId = Guid.NewGuid(),
                ProviderId = marker,
                Dataset = "budget-basis",
                Category = DataCategory.MarketData,
                JobId = index < harness ? "integration-test" : billableJobId,
                StartedAt = ProbeInstant,
                CompletedAt = ProbeInstant,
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

    /// <summary>A clock fixed at one instant, so a day's window is what the test put there (<c>WI-0289</c>).</summary>
    private sealed class ProbeTimeProvider(DateTimeOffset instant) : TimeProvider
    {
        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow() => instant;
    }
}
