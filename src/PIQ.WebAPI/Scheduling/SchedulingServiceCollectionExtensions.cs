using Hangfire;
using Hangfire.Dashboard;
using Hangfire.SqlServer;
using PIQ.Application.Scheduling;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;
using PIQ.Infrastructure.Persistence;

namespace PIQ.WebAPI.Scheduling;

/// <summary>
/// Options for the scheduled ingestion host (<c>PIQ:Scheduling</c>). The scheduler is off unless enabled, so
/// a host without SQL Server (a WASM-only build, a test host) starts without a job server (PIQ 07 §2).
/// </summary>
public sealed class SchedulingOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "PIQ:Scheduling";

    /// <summary>Whether the Hangfire server, its storage and the dashboard are hosted here.</summary>
    public bool Enabled { get; init; }

    /// <summary>Number of job workers. Two is enough for a single-node development host.</summary>
    public int WorkerCount { get; init; } = 2;

    /// <summary>Path the scheduler dashboard is mounted on.</summary>
    public string DashboardPath { get; init; } = "/hangfire";
}

/// <summary>
/// Hosts the scheduler: Hangfire on the SQL Server system of record, the secured dashboard at
/// <c>/hangfire</c> and the recurring ingestion jobs (WI-0017, WI-0018).
/// </summary>
public static class SchedulingServiceCollectionExtensions
{
    /// <summary>Connection-string name used for job storage.</summary>
    public const string StorageConnectionName = PersistenceServiceCollectionExtensions.ConnectionStringName;

    /// <summary>
    /// Registers Hangfire with SQL Server storage, the job server and the recurring jobs' dependencies.
    /// </summary>
    /// <param name="services">Service collection to extend.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="InvalidOperationException">The storage connection string is missing.</exception>
    public static IServiceCollection AddPiqScheduling(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var options = configuration.GetSection(SchedulingOptions.SectionName).Get<SchedulingOptions>()
                      ?? new SchedulingOptions();

        if (!options.Enabled)
        {
            return services;
        }

        var storageConnectionString = configuration.GetConnectionString(StorageConnectionName)
                                      ?? throw new InvalidOperationException(
                                          $"Connection string 'ConnectionStrings:{StorageConnectionName}' is not configured. The " +
                                          "scheduler cannot store jobs without the system of record.");

        services.AddHangfire(configuration => configuration
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(
                storageConnectionString,
                new SqlServerStorageOptions
                {
                    CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                    SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                    QueuePollInterval = TimeSpan.Zero,
                    UseRecommendedIsolationLevel = true,
                    DisableGlobalLocks = true,
                }));

        services.AddHangfireServer(serverOptions => serverOptions.WorkerCount = options.WorkerCount);

        // Jobs are resolved per execution from the request scope, so they may use the scoped DbContext.
        services.AddScoped<MarketDataIngestionJob>();
        services.AddScoped<NewsIngestionJob>();
        services.AddScoped<EndOfDayIndexingJob>();
        services.AddScoped<ConnectorAuditJob>();
        services.AddScoped<MemoryMaintenanceJob>();
        services.AddScoped<ThesisHealthRecalculationJob>();
        services.AddScoped<ITrackedOpportunityReader, TrackedOpportunityReader>();
        services.AddScoped<ITrackedTickerReader, TrackedTickerReader>();
        services.AddScoped<TierRefreshJob>();
        services.AddScoped<PiqScheduledJobs>();
        services.AddSingleton<ISchedulerJobLock, SqlServerSchedulerJobLock>();
        services.AddScoped<SchedulerJobGuard>();

        return services;
    }

    /// <summary>
    /// Maps the scheduler dashboard. Authorization is performed by the ASP.NET Core pipeline — the endpoint
    /// requires <see cref="PiqCapabilities.AdministrationManage"/> — so a caller without the capability gets a
    /// real 403 and an unauthenticated caller a real 401, instead of Hangfire's local-requests filter hiding
    /// the difference.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder.</param>
    /// <param name="options">Scheduling options carrying the dashboard path.</param>
    /// <returns>The endpoint convention builder for further configuration.</returns>
    public static IEndpointConventionBuilder MapPiqSchedulerDashboard(
        this IEndpointRouteBuilder endpoints,
        SchedulingOptions options)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(options);

        return endpoints
            .MapHangfireDashboard(
                options.DashboardPath,
                new DashboardOptions
                {
                    DashboardTitle = "PIQ Ingestion Scheduler",
                    AppPath = "/health",
                    // The ASP.NET authorization policy below is the gate; Hangfire's own local-requests filter
                    // would otherwise reject every remote caller with 401 before the policy could answer 403.
                    Authorization = [new PlatformAuthorizationFilter()],
                    DisplayStorageConnectionString = false,
                })
            .RequireAuthorization(PiqCapabilities.AdministrationManage);
    }

    /// <summary>Registers (or refreshes) the recurring ingestion jobs.</summary>
    /// <param name="services">Resolved service provider.</param>
    public static void RegisterPiqRecurringJobs(this IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var manager = services.GetRequiredService<IRecurringJobManager>();
        var options = new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc };

        // WAVE-3.30 (WI-0160, DEC-155): the entry points carry the multi-replica guard, so the registration stays a plain
        // AddOrUpdate of six ids (idempotent across replicas) while execution is serialised by Hangfire SQL storage.
        manager.AddOrUpdate<PiqScheduledJobs>(
            PiqRecurringJobIds.MarketDataHourly,
            job => job.RunMarketDataAsync(CancellationToken.None),
            Cron.Hourly(),
            options);

        manager.AddOrUpdate<PiqScheduledJobs>(
            PiqRecurringJobIds.NewsHourly,
            job => job.RunNewsAsync(CancellationToken.None),
            Cron.Hourly(15),
            options);

        // After the US close, so the day's bars exist before they are indexed.
        manager.AddOrUpdate<PiqScheduledJobs>(
            PiqRecurringJobIds.EndOfDayIndexing,
            job => job.RunEndOfDayAsync(CancellationToken.None),
            Cron.Daily(22, 30),
            options);

        manager.AddOrUpdate<PiqScheduledJobs>(
            PiqRecurringJobIds.ConnectorAuditWeekly,
            job => job.RunConnectorAuditAsync(CancellationToken.None),
            Cron.Weekly(DayOfWeek.Monday, 6),
            options);

        manager.AddOrUpdate<PiqScheduledJobs>(
            PiqRecurringJobIds.MemoryMaintenanceMonthly,
            job => job.RunMemoryMaintenanceAsync(CancellationToken.None),
            Cron.Monthly(1, 3),
            options);

        // Sunday before the market week: the review queue is current before anyone reads it (WI-0075).
        manager.AddOrUpdate<PiqScheduledJobs>(
            PiqRecurringJobIds.ThesisHealthWeekly,
            job => job.RunThesisHealthAsync(CancellationToken.None),
            Cron.Weekly(DayOfWeek.Sunday, 4),
            options);

        // WAVE-3.31 (WI-0213, DEC-156): the scheduled refresh runs on the cadence the subscription prescribes, so the tier and
        // the schedule cannot disagree. The budget still decides how many calls leave the host.
        using (var scope = services.CreateScope())
        {
            var cadence = scope.ServiceProvider.GetRequiredService<IRefreshPolicy>().Current.Cadence;

            manager.AddOrUpdate<PiqScheduledJobs>(
                PiqRecurringJobIds.TierRefresh,
                job => job.RunTierRefreshAsync(CancellationToken.None),
                RefreshCadence.Cron(cadence),
                options);
        }
    }

    /// <summary>
    /// Allows a request through Hangfire's own filter. The ASP.NET authorization policy on the mapped
    /// endpoint is what decides; this filter exists only so the two checks cannot disagree.
    /// </summary>
    private sealed class PlatformAuthorizationFilter : IDashboardAuthorizationFilter
    {
        /// <inheritdoc />
        public bool Authorize(DashboardContext context) => true;
    }
}

