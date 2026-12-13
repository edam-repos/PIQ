using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;

namespace PIQ.Infrastructure.Persistence;

/// <summary>
/// The refresh policy in force (<c>WI-0212</c>, <c>DEC-154</c>): the tier names the ceilings and the cadence, configuration may
/// override them, and the usage is counted from the ingestion runs the platform already records — no new table, no counter to
/// drift from the facts.
/// </summary>
/// <remarks>
/// The tier is read from <c>Refresh:Subscription</c>. An absent or unrecognised value falls back to the free defaults rather
/// than failing the host: a deployment that says nothing about its subscription must behave like the cheapest one, never like
/// the dearest.
/// <para>
/// **A run is counted only when a principal or the scheduler asked for it.** The harness — the integration suite, the smoke
/// and render fixtures, the seeding helpers — ingests recorded payloads: it calls no provider and spends none of the
/// subscription's quota, so counting it would let a test run spend the operator's day. Measured 2026-12-12:
/// <b>1 604</b> rows labelled <c>integration-test</c> against a ten-call allowance, which made every refresh on that host
/// impossible until midnight (<c>WI-0256</c>).
/// </para>
/// </remarks>
public sealed class RefreshPolicyService : IRefreshPolicy
{
    /// <summary>Configuration section the policy is read from.</summary>
    public const string SectionName = "Refresh";

    /// <summary>
    /// Job labels that are not tier calls: the harness ingests recorded payloads, so no provider is contacted and no quota is
    /// spent. A run carrying one of these labels is recorded like any other — it is simply not billable
    /// (<c>WI-0256</c>).
    /// </summary>
    public static IReadOnlySet<string> HarnessJobIds { get; } =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "integration-test",
            "smoke-test",
            "render-fixture",
            "seed",
        };

    private const double HoursPerDay = 24d;

    private readonly SqlServerDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RefreshPolicyService> _logger;

    private RefreshPolicy? _policy;

    /// <summary>Creates the service.</summary>
    /// <param name="db">System of record, for the recorded runs.</param>
    /// <param name="configuration">Configuration the tier and its overrides come from.</param>
    /// <param name="timeProvider">Clock for the budget windows.</param>
    /// <param name="logger">Logger for a tier that had to be defaulted.</param>
    public RefreshPolicyService(
        SqlServerDbContext db,
        IConfiguration configuration,
        TimeProvider timeProvider,
        ILogger<RefreshPolicyService> logger)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _db = db;
        _configuration = configuration;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public RefreshPolicy Current => _policy ??= Resolve(_configuration, _logger);

    /// <summary>
    /// Resolves the policy from configuration (<c>DEC-154</c>): the configured tier, its built-in limits, then any per-tier
    /// override. Exposed statically so the rule is testable without a database or a container.
    /// </summary>
    /// <param name="configuration">Configuration to read.</param>
    /// <param name="logger">Optional logger for a defaulted tier.</param>
    /// <returns>The policy in force.</returns>
    public static RefreshPolicy Resolve(IConfiguration configuration, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(SectionName);
        var configured = section["Subscription"];
        var defaulted = true;
        var tier = SubscriptionLevel.Developer;

        if (!string.IsNullOrWhiteSpace(configured) &&
            Enum.TryParse<SubscriptionLevel>(configured, ignoreCase: true, out var parsed))
        {
            tier = parsed;
            defaulted = false;
        }
        else if (!string.IsNullOrWhiteSpace(configured))
        {
            logger?.LogWarning(
                "Refresh subscription '{Configured}' is not a subscription level; the free defaults are used (DEC-154).",
                configured);
        }

        var builtIn = BuiltIn(tier);
        var overrides = section.GetSection($"Tiers:{tier}");

        return new RefreshPolicy(
            tier,
            defaulted,
            ReadInt(overrides, "CallsPerDay", builtIn.CallsPerDay),
            ReadInt(overrides, "CallsPerMonth", builtIn.CallsPerMonth),
            TimeSpan.FromHours(ReadDouble(overrides, "CadenceHours", builtIn.Cadence.TotalHours)));
    }

    /// <summary>
    /// The built-in limits per tier (<c>DEC-154</c>): the free tier is <see cref="SubscriptionLevel.Developer"/>, the lowest, and
    /// each step up buys more calls per day and month and a shorter cadence. Zero means unlimited.
    /// </summary>
    /// <param name="tier">Tier to read.</param>
    /// <returns>Its built-in limits.</returns>
    public static RefreshPolicy BuiltIn(SubscriptionLevel tier) => tier switch
    {
        SubscriptionLevel.Community => new RefreshPolicy(tier, false, 25, 250, TimeSpan.FromHours(12)),
        SubscriptionLevel.Standard => new RefreshPolicy(tier, false, 100, 1_000, TimeSpan.FromHours(6)),
        SubscriptionLevel.Professional => new RefreshPolicy(tier, false, 500, 5_000, TimeSpan.FromHours(1)),
        SubscriptionLevel.Enterprise => new RefreshPolicy(tier, false, 0, 0, TimeSpan.FromMinutes(15)),
        _ => new RefreshPolicy(SubscriptionLevel.Developer, false, 10, 100, TimeSpan.FromHours(HoursPerDay)),
    };

    /// <inheritdoc />
    public async Task<RefreshDecision> DecideAsync(int calls, CancellationToken cancellationToken = default)
    {
        var policy = Current;
        var now = _timeProvider.GetUtcNow();

        var dayStart = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var monthStart = new DateTimeOffset(new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc));

        // Grouped rather than counted, because a refusal has to be able to say what consumed the window: "89 are recorded"
        // is not actionable, "79 refresh, 6 news, 4 backfill" is (WI-0256). The harness's rows are grouped like the rest and
        // then left out of the total.
        var dayGroups = await _db.ConnectorIngestionRuns
            .Where(run => run.StartedAt >= dayStart)
            .GroupBy(run => run.JobId)
            .Select(group => new RunGroup(group.Key, group.Count()))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var monthGroups = await _db.ConnectorIngestionRuns
            .Where(run => run.StartedAt >= monthStart)
            .GroupBy(run => run.JobId)
            .Select(group => new RunGroup(group.Key, group.Count()))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var (dayUsed, dayBreakdown) = Billable(dayGroups);
        var (monthUsed, _) = Billable(monthGroups);

        var day = new RefreshBudget(dayStart, dayStart.AddDays(1), dayUsed, policy.CallsPerDay);
        var month = new RefreshBudget(monthStart, monthStart.AddMonths(1), monthUsed, policy.CallsPerMonth);

        var needed = Math.Max(1, calls);

        if (day.Remaining < needed)
        {
            return new RefreshDecision(
                false,
                $"The {policy.Subscription} tier allows {policy.CallsPerDay} refresh calls a day and {dayUsed} are recorded " +
                $"({dayBreakdown}); this act needs {needed} and the day's budget renews at {day.NextWindowStart:u}. " +
                $"Harness runs do not count.",
                policy,
                day,
                month);
        }

        if (month.Remaining < needed)
        {
            return new RefreshDecision(
                false,
                $"The {policy.Subscription} tier allows {policy.CallsPerMonth} refresh calls a month and {monthUsed} are recorded; " +
                $"this act needs {needed} and the month's budget renews at {month.NextWindowStart:u}.",
                policy,
                day,
                month);
        }

        return new RefreshDecision(true, null, policy, day, month);
    }

    /// <summary>
    /// Whether a recorded run spent the subscription's quota: every run does except the harness's (<c>WI-0256</c>). An
    /// unlabelled run is counted, because a call the platform cannot attribute is still a call.
    /// </summary>
    /// <param name="jobId">The run's job label, when it carries one.</param>
    /// <returns><c>false</c> only for the harness labels.</returns>
    public static bool IsBillableCall(string? jobId) =>
        string.IsNullOrWhiteSpace(jobId) || !HarnessJobIds.Contains(jobId);

    /// <summary>One job label's run count within a window.</summary>
    /// <param name="JobId">The label, or <c>null</c> when the run carries none.</param>
    /// <param name="Count">How many runs it accounts for.</param>
    public sealed record RunGroup(string? JobId, int Count);

    /// <summary>
    /// The billable total of a window, with the labels that made it up so a refusal can name them.
    /// </summary>
    /// <param name="groups">Every label in the window, harness included.</param>
    /// <returns>The billable count and a short breakdown, largest first.</returns>
    private static (int Total, string Breakdown) Billable(IReadOnlyCollection<RunGroup> groups)
    {
        var counted = groups
            .Where(group => IsBillableCall(group.JobId))
            .OrderByDescending(group => group.Count)
            .ThenBy(group => group.JobId, StringComparer.Ordinal)
            .ToArray();

        var total = counted.Sum(group => group.Count);

        var breakdown = counted.Length == 0
            ? "no billable call"
            : string.Join(", ", counted.Take(3).Select(group => $"{group.JobId ?? "(unlabelled)"} {group.Count}"))
              + (counted.Length > 3 ? ", …" : string.Empty);

        return (total, breakdown);
    }

    private static int ReadInt(IConfiguration section, string key, int fallback) =>
        int.TryParse(section[key], out var value) && value >= 0 ? value : fallback;

    private static double ReadDouble(IConfiguration section, string key, double fallback) =>
        double.TryParse(section[key], out var value) && value > 0 ? value : fallback;
}
