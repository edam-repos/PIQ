namespace PIQ.Messaging.RabbitMq;

/// <summary>
/// Broker connection and queue settings (<c>PIQ:Agents:Bus:RabbitMq</c>, <c>WI-0117</c>).
/// </summary>
/// <remarks>
/// The password is not declared here as a default and must never be. It arrives from the git-ignored <c>.env</c> through
/// the host's placeholder expansion (<c>DEC-062</c>); an empty password means the transport is unconfigured and the bus
/// reports that reason instead of connecting as <c>guest</c>.
/// </remarks>
public sealed class RabbitMqBusOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "PIQ:Agents:Bus:RabbitMq";

    /// <summary>Broker host name.</summary>
    public string Host { get; init; } = "localhost";

    /// <summary>AMQP port.</summary>
    public int Port { get; init; } = 5672;

    /// <summary>Virtual host the PIQ queues live in.</summary>
    public string VirtualHost { get; init; } = "piq";

    /// <summary>Broker user, from <c>RABBITMQ_DEFAULT_USER</c>.</summary>
    public string UserName { get; init; } = "piq";

    /// <summary>Broker password, from <c>RABBITMQ_DEFAULT_PASS</c>; empty means unconfigured.</summary>
    public string Password { get; init; } = string.Empty;

    /// <summary>Messages a consumer may hold before the broker stops pushing.</summary>
    public int PrefetchCount { get; init; } = 16;

    /// <summary>How long a first connection attempt may take before the bus reports it cannot start.</summary>
    public int ConnectionTimeoutSeconds { get; init; } = 10;

    /// <summary>Whether a password is configured.</summary>
    public bool HasPassword => !string.IsNullOrWhiteSpace(Password);

    /// <summary>The AMQP endpoint this configuration names, without the credential.</summary>
    public Uri BrokerUri =>
        new($"rabbitmq://{Host}:{Port}/{VirtualHost}");
}
