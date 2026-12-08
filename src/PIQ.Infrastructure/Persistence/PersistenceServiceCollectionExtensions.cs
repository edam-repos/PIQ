using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Persistence.Repositories;

namespace PIQ.Infrastructure.Persistence;

/// <summary>
/// Registers the relational system of record (docs/project-specifications.md §4.1).
/// </summary>
public static class PersistenceServiceCollectionExtensions
{
    /// <summary>Configuration key holding the SQL Server connection string.</summary>
    public const string ConnectionStringName = "SqlServerConnection";

    /// <summary>
    /// Registers <see cref="SqlServerDbContext"/> using <c>ConnectionStrings:SqlServerConnection</c>.
    /// </summary>
    /// <param name="services">Service collection to extend.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="InvalidOperationException">The SQL Server connection string is not configured.</exception>
    public static IServiceCollection AddPiqSqlServerPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Configuration is resolved when the context is built, not when it is registered, so test hosts,
        // environment variables and secret stores that compose configuration later still take effect (DEC-004).
        services.AddDbContext<SqlServerDbContext>((serviceProvider, options) =>
        {
            var connectionString = serviceProvider
                .GetRequiredService<IConfiguration>()
                .GetConnectionString(ConnectionStringName);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"Connection string 'ConnectionStrings:{ConnectionStringName}' is not configured. " +
                    "The relational system of record cannot start without it.");
            }

            options.UseSqlServer(connectionString, sqlServer =>
                sqlServer.MigrationsAssembly(typeof(SqlServerDbContext).Assembly.GetName().Name));
        });

        // Repository services over the system of record (WAVE-1.3). Scoped, because each one holds the
        // request's unit of work: a singleton over a DbContext breaks host validation only at resolution time.
        services.TryAddScoped<IRefreshPolicy, RefreshPolicyService>();
        services.TryAddScoped<PIQ.Domain.Opportunities.IFillStateReader, FillStateReader>();
        services.TryAddScoped<IOpportunityPurgeService, OpportunityPurgeService>();
        services.TryAddScoped<IOpportunityRepository, OpportunityRepository>();
        services.TryAddScoped<IOpportunityLifecycleRepository, OpportunityLifecycleRepository>();
        services.TryAddScoped<IThesisRepository, ThesisRepository>();
        services.TryAddScoped<IFinancialPerformanceRepository, FinancialPerformanceRepository>();
        services.TryAddScoped<IOpportunityMetricsRepository, OpportunityMetricsRepository>();
        services.TryAddScoped<IExpectationGovernanceRepository, ExpectationGovernanceRepository>();
        services.TryAddScoped<IPerformanceAttributionRepository, PerformanceAttributionRepository>();
        services.TryAddScoped<IEventRecalibrationRepository, EventRecalibrationRepository>();
        services.TryAddScoped<IOpportunityBarRepository, OpportunityBarRepository>();
        services.TryAddScoped<IOptionChainRepository, OptionChainRepository>();
        services.TryAddScoped<IPortfolioRiskRepository, PortfolioRiskRepository>();

        return services;
    }
}
