using Edam.Data.Catalog.Contracts;
using Edam.Data.Catalog.FileSystem;
using Edam.Data.Catalog.MsSql;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Domain.Interfaces;

namespace PIQ.Infrastructure.Catalog;

/// <summary>
/// Registers the unstructured content catalog (PIQ 02 "Content Catalog", WI-0009) on top of
/// <c>Edam.Data.Catalog</c>.
/// </summary>
public static class ContentCatalogServiceCollectionExtensions
{
    /// <summary>Configuration key for the storage back-end selector.</summary>
    public const string TargetKey = ContentCatalogOptions.SectionName + ":Target";

    /// <summary>Configuration key for the catalog root directory.</summary>
    public const string RootKey = ContentCatalogOptions.SectionName + ":Root";

    /// <summary>Configuration key for the catalog container identifier.</summary>
    public const string ContainerIdKey = ContentCatalogOptions.SectionName + ":ContainerId";

    /// <summary>Connection-string name for the relational (MS-SQL) catalog target.</summary>
    public const string CatalogConnectionName = "PiqCatalog";

    /// <summary>
    /// Registers <see cref="IContentCatalog"/> and the catalog seams it depends on
    /// (<see cref="ICatalogStore"/>, <see cref="IContentStore"/>).
    /// </summary>
    /// <param name="services">Service collection to extend.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="InvalidOperationException">The configured target has no registered provider.</exception>
    public static IServiceCollection AddPiqContentCatalog(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Options are resolved when the catalog is first requested, not at registration (DEC-004), so test
        // hosts and late-composed configuration can redirect the catalog root.
        services.AddSingleton(serviceProvider =>
        {
            var configurationRoot = serviceProvider.GetRequiredService<IConfiguration>();

            return BuildOptions(configurationRoot);
        });

        services.AddSingleton<ICatalogStore>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<ContentCatalogOptions>();

            return IsRelational(options.Target)
                ? new MsSqlCatalogStore(ResolveCatalogConnection(serviceProvider))
                : new FileSystemCatalogStore(options.Root);
        });

        services.AddSingleton<IContentStore>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<ContentCatalogOptions>();

            return IsRelational(options.Target)
                ? new MsSqlContentStore(ResolveCatalogConnection(serviceProvider))
                : new FileSystemContentStore(options.Root);
        });

        services.AddSingleton<IContentCatalog, EdamContentCatalog>();

        return services;
    }

    /// <summary>True for the relational (MS-SQL) targets — <c>mssql</c>, <c>sqlserver</c>, <c>sql-server</c>.</summary>
    private static bool IsRelational(string target)
        => target is "mssql" or "sqlserver" or "sql-server" or "sql server" or "tsql";

    /// <summary>
    /// The catalog DSN. Resolved at resolution time (`DEC-011`); the container instance requires
    /// <c>TrustServerCertificate=True</c> because its certificate is self-signed and SqlClient 6 encrypts
    /// by default.
    /// </summary>
    private static string ResolveCatalogConnection(IServiceProvider serviceProvider)
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        var connectionString = configuration.GetConnectionString(CatalogConnectionName);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string 'ConnectionStrings:{CatalogConnectionName}' is required when " +
                $"'{TargetKey}' is relational. See compose.yaml (catalog-mssql, port 1434).");
        }

        return connectionString;
    }

    private static ContentCatalogOptions BuildOptions(IConfiguration configuration)
    {
        var target = configuration[TargetKey] ?? "filesystem";

        if (!string.Equals(target, "filesystem", StringComparison.OrdinalIgnoreCase) && !IsRelational(target))
        {
            throw new InvalidOperationException(
                $"Catalog target '{target}' is not registered. Supported targets: 'filesystem' and 'mssql'. " +
                "A blob provider is added by referencing its Edam.Data.Catalog project and registering it " +
                $"against '{TargetKey}'.");
        }

        return new ContentCatalogOptions
        {
            Target = target,
            Root = string.IsNullOrWhiteSpace(configuration[RootKey])
                ? ContentCatalogOptions.DefaultRoot
                : configuration[RootKey]!,
            ContainerId = string.IsNullOrWhiteSpace(configuration[ContainerIdKey])
                ? ContentCatalogOptions.DefaultContainerId
                : configuration[ContainerIdKey]!,
        };
    }
}
