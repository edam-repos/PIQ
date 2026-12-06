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
/// </remarks>
public sealed class RefreshPolicyService : IRefreshPolicy
{
    /// <summary>Configuration section the policy is read from.</summary>
    public const string SectionName = "Refresh";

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

        var dayUsed = await _db.ConnectorIngestionRuns
            .CountAsync(run => run.StartedAt >= dayStart, cancellationToken)
            .ConfigureAwait(false);

        var monthUsed = await _db.ConnectorIngestionRuns
            .CountAsync(run => run.StartedAt >= monthStart, cancellationToken)
            .ConfigureAwait(false);

        var day = new RefreshBudget(dayStart, dayStart.AddDays(1), dayUsed, policy.CallsPerDay);
        var month = new RefreshBudget(monthStart, monthStart.AddMonths(1), monthUsed, policy.CallsPerMonth);

        var needed = Math.Max(1, calls);

        if (day.Remaining < needed)
        {
            return new RefreshDecision(
                false,
                $"The {policy.Subscription} tier allows {policy.CallsPerDay} refresh calls a day and {dayUsed} are recorded; " +
                $"this act needs {needed} and the day's budget renews at {day.NextWindowStart:u}.",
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

    private static int ReadInt(IConfiguration section, string key, int fallback) =>
        int.TryParse(section[key], out var value) && value >= 0 ? value : fallback;

    private static double ReadDouble(IConfiguration section, string key, double fallback) =>
        double.TryParse(section[key], out var value) && value > 0 ? value : fallback;
}
