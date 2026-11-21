using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Domain.Interfaces;

namespace PIQ.Infrastructure.Search;

/// <summary>
/// Registers the PostgreSQL search and metadata engine (docs/project-specifications.md §4.2).
/// </summary>
public static class SearchServiceCollectionExtensions
{
    /// <summary>Configuration key holding the PostgreSQL connection string.</summary>
    public const string ConnectionStringName = "PostgreSqlConnection";

    /// <summary>
    /// Registers <see cref="PostgreSqlDbContext"/> and the search repositories using
    /// <c>ConnectionStrings:PostgreSqlConnection</c>.
    /// </summary>
    /// <param name="services">Service collection to extend.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="InvalidOperationException">The PostgreSQL connection string is not configured.</exception>
    public static IServiceCollection AddPiqPostgreSqlSearch(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Resolved when the context is built (DEC-004) so late-composed configuration still applies.
        services.AddDbContext<PostgreSqlDbContext>((serviceProvider, options) =>
        {
            var connectionString = serviceProvider
                .GetRequiredService<IConfiguration>()
                .GetConnectionString(ConnectionStringName);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"Connection string 'ConnectionStrings:{ConnectionStringName}' is not configured. " +
                    "The search and metadata engine cannot start without it.");
            }

            options.UseNpgsql(connectionString);
        });

        services.AddScoped<IKnowledgeSearchRepository, PostgreSqlKnowledgeSearchRepository>();
        services.AddScoped<IEventMetadataRepository, PostgreSqlEventMetadataRepository>();

        // Digital Investment Memory (WI-0033): the records that have no home in the system of record, searched
        // together with the indexed facts through tsvector (DEC-045).
        services.AddScoped<IMemoryRepository, PostgreSqlMemoryRepository>();

        return services;
    }
}

