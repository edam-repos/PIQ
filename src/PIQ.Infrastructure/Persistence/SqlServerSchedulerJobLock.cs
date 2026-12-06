using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PIQ.Domain.Interfaces;

namespace PIQ.Infrastructure.Persistence;

/// <summary>
/// The scheduler's cross-process lock, taken from the system of record (<c>WI-0217</c>, <c>DEC-160</c>): a SQL Server **application
/// lock** (<c>sp_getapplock</c>, session-scoped) named after the job. A second replica asking for the same name is refused at once,
/// so it skips the run instead of duplicating it; the lock vanishes with the connection, so a crashed replica cannot hold it for ever.
/// </summary>
/// <remarks>
/// The lock is deliberately not a table: an application lock is what SQL Server provides for exactly this, it needs no schema, and
/// the probe that falsified the previous guard can verify it by timing two runs.
/// </remarks>
public sealed class SqlServerSchedulerJobLock : ISchedulerJobLock
{
    private const string AcquireCommand = "sp_getapplock";

    private readonly string _connectionString;
    private readonly ILogger<SqlServerSchedulerJobLock> _logger;

    /// <summary>Creates the lock.</summary>
    /// <param name="configuration">Configuration carrying the system-of-record connection string.</param>
    /// <param name="logger">Logger for a contended lock.</param>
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

        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await using var command = connection.CreateCommand();

            // The return code is read as a value, not as a ReturnValue parameter: a silently defaulted return value would make
            // every caller believe it held the lock, which is exactly how a guard fails open (WI-0217).
            command.CommandType = CommandType.Text;
            command.CommandText = $"""
                DECLARE @code int;
                EXEC @code = {AcquireCommand}
                    @Resource = @Resource,
                    @LockMode = 'Exclusive',
                    @LockOwner = 'Session',
                    @LockTimeout = 0;
                SELECT @code;
                """;
            command.Parameters.AddWithValue("@Resource", $"piq-scheduler:{resource}");

            var returned = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            var granted = returned is int code && code >= 0;

            // WAVE-3.36 (WI-0217): the measurement that answers the open finding - which session asked, and what it answered.
            await using (var probe = connection.CreateCommand())
            {
                probe.CommandText = "SELECT @@SPID";
                var spid = await probe.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);

                _logger.LogInformation(
                    "Scheduler lock '{Resource}': session {Spid} asked, answer {Code}, granted {Granted}",
                    resource,
                    spid,
                    returned,
                    granted);
            }

            // 0 and 1 mean the lock was granted; -1 is the timeout, -2 a deadlock victim, -3 a parameter error.
            if (granted)
            {
                return new HeldLock(connection, $"piq-scheduler:{resource}");
            }

            _logger.LogInformation(
                "Scheduler lock '{Resource}' is held by another replica (return {Code}); this replica skips the run",
                resource,
                returned);
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }

        await connection.DisposeAsync().ConfigureAwait(false);

        return null;
    }

    /// <summary>Holds the open connection: session-scoped locks end when the connection closes.</summary>
    private sealed class HeldLock(SqlConnection connection, string resource) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "sp_releaseapplock";
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@LockOwner", "Session");
            command.Parameters.AddWithValue("@Resource", resource);

            try
            {
                await command.ExecuteNonQueryAsync().ConfigureAwait(false);
            }
            catch (SqlException)
            {
                // The connection closing releases the session lock regardless; a failed release is not a run failure.
            }
            finally
            {
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }
    }
}
