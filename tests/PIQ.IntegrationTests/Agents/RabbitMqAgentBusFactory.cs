using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using PIQ.IntegrationTests.Security;

namespace PIQ.IntegrationTests.Agents;

/// <summary>
/// Boots the API with the RabbitMQ transport enabled and a queue namespace of its own (<c>WI-0120</c>, <c>DEC-098</c>).
/// The broker is the compose group's; the credentials are the ones the developer's git-ignored <c>.env</c> gives the
/// compose service, so the test host and the broker cannot drift apart.
/// </summary>
public sealed class RabbitMqAgentBusFactory : PiqWebApplicationFactory
{
    /// <summary>
    /// Queue namespace for this host. Fixed rather than per-run: the endpoints must be durable (a non-durable receive
    /// endpoint makes MassTransit 8.5.7's send topology fail), so a per-run prefix would leave sixteen queues behind on
    /// every run. A fixed namespace is reused, and every fact consumes what it publishes.
    /// </summary>
    public string QueuePrefix => "piq.agent.tests";

    /// <summary>Broker user the compose group creates.</summary>
    public static string BrokerUserName =>
        Environment.GetEnvironmentVariable("RABBITMQ_DEFAULT_USER") ?? "piq";

    /// <summary>Broker password the compose group creates; empty when the developer has not copied <c>.env</c>.</summary>
    public static string BrokerPassword =>
        Environment.GetEnvironmentVariable("RABBITMQ_DEFAULT_PASS") ?? string.Empty;

    /// <summary>Virtual host the compose group creates.</summary>
    public static string BrokerVirtualHost =>
        Environment.GetEnvironmentVariable("RABBITMQ_DEFAULT_VHOST") ?? "piq";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        base.ConfigureWebHost(builder);

        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PIQ:Agents:Bus:Transport"] = "rabbitmq",
                ["PIQ:Agents:Bus:QueuePrefix"] = QueuePrefix,
                ["PIQ:Agents:Bus:RabbitMq:Host"] = "localhost",
                ["PIQ:Agents:Bus:RabbitMq:Port"] = "5672",
                ["PIQ:Agents:Bus:RabbitMq:VirtualHost"] = BrokerVirtualHost,
                ["PIQ:Agents:Bus:RabbitMq:UserName"] = BrokerUserName,
                ["PIQ:Agents:Bus:RabbitMq:Password"] = BrokerPassword,
                ["PIQ:Agents:Bus:RabbitMq:ConnectionTimeoutSeconds"] = "10",
                ["PIQ:Agents:CollaborationTimeoutSeconds"] = "10",
                ["PIQ:Agents:TurnTimeoutSeconds"] = "30",
                // WAVE-6.1 (WI-0305): the hosted loop would compete for these queues; the facts drive the pump themselves.
                ["PIQ:Agents:TurnLoop"] = "false",
            }));
    }
}
