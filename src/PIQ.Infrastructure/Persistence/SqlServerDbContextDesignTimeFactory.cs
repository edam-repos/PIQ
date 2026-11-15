using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PIQ.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by the EF Core tools (<c>dotnet ef migrations add</c>,
/// <c>dotnet ef database update</c>). It keeps migration generation independent of web-host startup
/// wiring while still honouring an explicit connection string through
/// <c>PIQ_SQLSERVER_CONNECTION</c>.
/// </summary>
public sealed class SqlServerDbContextDesignTimeFactory : IDesignTimeDbContextFactory<SqlServerDbContext>
{
    /// <summary>Environment variable that overrides the design-time connection string.</summary>
    public const string ConnectionEnvironmentVariable = "PIQ_SQLSERVER_CONNECTION";

    /// <summary>Connection string used when no override is supplied (local integrated security).</summary>
    public const string DefaultDesignTimeConnectionString =
        "Server=localhost,1433;Database=PIQ_SystemOfRecord;Trusted_Connection=True;TrustServerCertificate=True;";

    /// <inheritdoc />
    public SqlServerDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = DefaultDesignTimeConnectionString;
        }

        var options = new DbContextOptionsBuilder<SqlServerDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new SqlServerDbContext(options);
    }
}
