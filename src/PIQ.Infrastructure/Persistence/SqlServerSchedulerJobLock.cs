using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PIQ.Domain.Interfaces;

namespace PIQ.Infrastructure.Persistence;

/// <summary>
/// The scheduler's cross-process lock, taken from the system of record (<c>WI-0217</c>, <c>DEC-160</c>): a SQL Server **application
/// lock** named after the job, held inside an open transaction for the run's duration. A second replica asking for the same name is
/// refused at once, so it skips the run instead of duplicating it; a crashed replica's transaction ends and releases the lock.
/// </summary>
/// <remarks>
/// The lock is transaction-scoped on purpose. Session-scoped locks were granted to two replicas in the probe on <c>WAVE-3.36</c>
/// (sessions 52 and 54, both answer 0, one row in <c>sys.dm_tran_locks</c>), so the owner is the transaction the holder keeps open —
/// the pattern SQL Server documents for a lock that must outlive a single statement. The lock is not a table: an application lock
/// needs no schema and is what the database provides for exactly this.
/// </remarks>
public sealed class SqlServerSchedulerJobLock : ISchedulerJobLock
{
    private const string ResourcePrefix = "piq-scheduler:";

    private readonly string _connectionString;
    private readonly ILogger<SqlServerSchedulerJobLock> _logger;

    /// <summary>Creates the lock.</summary>
    /// <param name="configuration">Configuration carrying the system-of-record connection string.</param>
    /// <param name="logger">Logger for the measurement and a contended lock.</param>
    public SqlServerSchedulerJobLock(
        IConfiguration configuration,
        ILogger<SqlServerSchedulerJobLock> logger)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(logger);

        _connectionString = configuration.GetConnectionString(PersistenceServiceCollectionExtensions.ConnectionStringName)
                            ?? throw new InvalidOperationException(
                                "The scheduler lock needs the system-of-record connection string " +
                                $"('ConnectionStrings:{PersistenceServiceCollectionExtensions.ConnectionStringName}').");

        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IAsyncDisposable?> TryAcquireAsync(string resource, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);

        var fullResource = ResourcePrefix + resource;
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        SqlTransaction? transaction = null;

        try
        {
            transaction = (SqlTransaction)await connection
                .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken)
                .ConfigureAwait(false);

            var (returned, database, spid) = await AskAsync(connection, transaction, fullResource, cancellationToken)
                .ConfigureAwait(false);

            var granted = returned >= 0;

            // The measurement that answers WAVE-3.36's open finding: the full resource, the database it names, the session that
            // asked, and the answer. Without all four, "granted twice" cannot be told from "two different resources".
            _logger.LogInformation(
                "Scheduler lock '{Resource}' ({Length} chars): answer {Code}, granted {Granted}, database {Database}, session {Spid}",
                fullResource,
                fullResource.Length,
                returned,
                granted,
                database,
                spid);

            // 0 and 1 mean the lock was granted; -1 is the timeout, -2 a deadlock victim, -3 a parameter error.
            if (granted)
            {
                return new HeldLock(connection, transaction, fullResource, _logger);
            }

            _logger.LogInformation(
                "Scheduler lock '{Resource}' is held by another replica (return {Code}); this replica skips the run",
                fullResource,
                returned);
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync().ConfigureAwait(false);
            }

            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }

        if (transaction is not null)
        {
            await transaction.DisposeAsync().ConfigureAwait(false);
        }

        await connection.DisposeAsync().ConfigureAwait(false);

        return null;
    }

    private static async Task<(int Code, string Database, int Spid)> AskAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string fullResource,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandType = CommandType.Text;
        command.CommandText = """
            DECLARE @code int;
            EXEC @code = sp_getapplock
                @Resource = @Resource,
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 0;
            SELECT @code AS code, DB_NAME() AS database_name, @@SPID AS spid;
            """;
        command.Parameters.AddWithValue("@Resource", fullResource);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return (-1, "(none)", 0);
        }

        // sp_getapplock answers smallint and @@SPID is smallint: read them by value, never by the typed getter.
        var code = reader.IsDBNull(0) ? -1 : Convert.ToInt32(reader.GetValue(0), System.Globalization.CultureInfo.InvariantCulture);
        var database = reader.IsDBNull(1) ? "(none)" : reader.GetString(1);
        var spid = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2), System.Globalization.CultureInfo.InvariantCulture);

        return (code, database, spid);
    }

    /// <summary>Holds the transaction open: a transaction-scoped lock ends when it commits or rolls back.</summary>
    private sealed class HeldLock(
        SqlConnection connection,
        SqlTransaction transaction,
        string resource,
        ILogger logger) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                await using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "sp_releaseapplock";
                command.Parameters.AddWithValue("@LockOwner", "Transaction");
                command.Parameters.AddWithValue("@Resource", resource);

                var released = command.Parameters.Add("@Code", SqlDbType.Int);
                released.Direction = ParameterDirection.ReturnValue;

                await command.ExecuteNonQueryAsync().ConfigureAwait(false);

                logger.LogInformation(
                    "Scheduler lock '{Resource}' released with {Code}",
                    resource,
                    released.Value);
            }
            catch (SqlException)
            {
                // Committing the transaction releases the lock regardless; a failed release is not a run failure.
            }
            finally
            {
                await transaction.CommitAsync().ConfigureAwait(false);
                await transaction.DisposeAsync().ConfigureAwait(false);
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }
    }
}
