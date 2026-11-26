namespace PIQ.WebAPI.Configuration;

/// <summary>
/// Describes a connection string by its <b>host and database only</b>, so a deployment can say which backing services
/// it is bound to without printing a credential (`WAVE-3.4`, `DEC-125`).
/// <para>
/// The full connection string is never returned, logged or concatenated: the method parses the semicolon-separated
/// pairs, keeps the two named values and discards the rest. A password therefore cannot leak through a log line even
/// if the configured shape changes, because nothing but the host and the database is ever read.
/// </para>
/// </summary>
public static class BackingServiceSummary
{
    /// <summary>Returned when the connection string is absent or blank.</summary>
    public const string NotConfigured = "(not configured)";

    /// <summary>Returned for a value the connection string does not carry.</summary>
    public const string Unknown = "?";

    /// <summary>Describes a connection string as <c>host/database</c>.</summary>
    /// <param name="connectionString">The configured connection string; may be null or blank.</param>
    /// <param name="hostKey">Key that carries the host, for example <c>Server</c> or <c>Host</c>.</param>
    /// <param name="databaseKey">Key that carries the database, for example <c>Database</c>.</param>
    /// <returns><c>host/database</c>, or <see cref="NotConfigured"/> when there is no value.</returns>
    public static string Describe(string? connectionString, string hostKey, string databaseKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hostKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseKey);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return NotConfigured;
        }

        string? host = null;
        string? database = null;

        foreach (var part in connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var separator = part.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            var name = part[..separator].Trim();
            var value = part[(separator + 1)..].Trim();

            if (name.Equals(hostKey, StringComparison.OrdinalIgnoreCase))
            {
                host = value;
            }
            else if (name.Equals(databaseKey, StringComparison.OrdinalIgnoreCase))
            {
                database = value;
            }
        }

        return $"{host ?? Unknown}/{database ?? Unknown}";
    }
}
