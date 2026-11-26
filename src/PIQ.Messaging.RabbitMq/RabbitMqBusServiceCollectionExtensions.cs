using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using PIQ.AgentEngine;
using PIQ.AgentEngine.Bus;

namespace PIQ.Messaging.RabbitMq;

/// <summary>
/// Composition root for the broker transport (<c>WI-0117</c>): the one place that decides the PIQ bus is carried by
/// RabbitMQ.
/// </summary>
public static class RabbitMqBusServiceCollectionExtensions
{
    /// <summary>Replaces the in-process bus with the RabbitMQ transport when <c>PIQ:Agents:Bus:Transport</c> is <c>rabbitmq</c>.</summary>
    /// <param name="services">Service collection to extend.</param>
    /// <param name="configuration">Application configuration the broker section is read from.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static IServiceCollection AddPiqRabbitMqAgentBus(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Options are built on first resolution, not at registration (DEC-011), so a test host can substitute the broker
        // connection after the container is composed.
        services.TryAddSingleton(serviceProvider =>
            CreateOptions(serviceProvider.GetRequiredService<IConfiguration>()));

        services.RemoveAll<IAgentMessageBus>();
        services.AddSingleton<IAgentMessageBus>(provider =>
            new MassTransitAgentMessageBus(
                provider.GetRequiredService<RabbitMqBusOptions>(),
                provider.GetRequiredService<AgentBusOptions>(),
                provider.GetRequiredService<AgentOptions>(),
                provider.GetRequiredService<AgentMessageLedger>(),
                provider.GetRequiredService<ILogger<MassTransitAgentMessageBus>>()));

        return services;
    }

    /// <summary>
    /// Reads <c>PIQ:Agents:Bus:RabbitMq</c>, refusing a port, a prefetch count or a timeout that could not work. A
    /// missing password is **not** rejected here: the host starts, and the bus reports the reason on first use, so a
    /// developer without a broker does not lose the whole API (<c>DEC-098</c>).
    /// </summary>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The bound broker options.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> is null.</exception>
    /// <exception cref="InvalidOperationException">A value is outside the range a broker connection can use.</exception>
    public static RabbitMqBusOptions CreateOptions(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(RabbitMqBusOptions.SectionName);
        var defaults = new RabbitMqBusOptions();

        var host = section["Host"] ?? defaults.Host;
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new InvalidOperationException($"{RabbitMqBusOptions.SectionName}:Host must name the broker.");
        }

        var port = section.GetValue("Port", defaults.Port);
        if (port is < 1 or > 65535)
        {
            throw new InvalidOperationException($"{RabbitMqBusOptions.SectionName}:Port must be between 1 and 65535.");
        }

        var virtualHost = section["VirtualHost"] ?? defaults.VirtualHost;
        if (string.IsNullOrWhiteSpace(virtualHost))
        {
            throw new InvalidOperationException($"{RabbitMqBusOptions.SectionName}:VirtualHost must name a virtual host.");
        }

        var userName = section["UserName"] ?? defaults.UserName;
        if (string.IsNullOrWhiteSpace(userName))
        {
            throw new InvalidOperationException($"{RabbitMqBusOptions.SectionName}:UserName must name a broker user.");
        }

        var prefetch = section.GetValue("PrefetchCount", defaults.PrefetchCount);
        if (prefetch <= 0)
        {
            throw new InvalidOperationException($"{RabbitMqBusOptions.SectionName}:PrefetchCount must be positive.");
        }

        var timeout = section.GetValue("ConnectionTimeoutSeconds", defaults.ConnectionTimeoutSeconds);
        if (timeout <= 0)
        {
            throw new InvalidOperationException($"{RabbitMqBusOptions.SectionName}:ConnectionTimeoutSeconds must be positive.");
        }

        return new RabbitMqBusOptions
        {
            Host = host,
            Port = port,
            VirtualHost = virtualHost,
            UserName = userName,
            Password = section["Password"] ?? defaults.Password,
            PrefetchCount = prefetch,
            ConnectionTimeoutSeconds = timeout,
        };
    }
}
