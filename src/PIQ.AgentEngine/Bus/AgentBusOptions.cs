using System.Globalization;
using PIQ.AgentEngine.Channels;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Bus;

/// <summary>Which transport carries the agent envelopes (<c>PIQ:Agents:Bus:Transport</c>, <c>WI-0116</c>).</summary>
public enum AgentBusTransport
{
    /// <summary>The bounded <c>System.Threading.Channels</c> of <c>AgentChannelRouter</c>; the default, and broker-free.</summary>
    InProcess = 0,

    /// <summary>A RabbitMQ broker behind the same <see cref="IAgentMessageBus"/> contract (<c>DEC-096</c>).</summary>
    RabbitMq = 1,
}

/// <summary>
/// Configuration for the agent message bus (<c>PIQ:Agents:Bus</c>, <c>WI-0116</c>): the switch, the queue namespace and
/// the duplicate window. No credential lives here — broker credentials are transport configuration and arrive from
/// <c>.env</c> (<c>DEC-062</c>, <c>DEC-099</c>).
/// </summary>
public sealed class AgentBusOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "PIQ:Agents:Bus";

    /// <summary>Default queue namespace; role and kind are appended to it, lower-cased.</summary>
    public const string DefaultQueuePrefix = "piq.agent";

    /// <summary>How many delivered <c>MessageId</c> values a process remembers for duplicate suppression.</summary>
    public const int DefaultDedupeWindow = 4096;

    /// <summary>Which transport answers <see cref="IAgentMessageBus"/>.</summary>
    public AgentBusTransport Transport { get; init; } = AgentBusTransport.InProcess;

    /// <summary>Namespace every broker queue starts with, so a test host can keep its queues apart.</summary>
    public string QueuePrefix { get; init; } = DefaultQueuePrefix;

    /// <summary>Bounded duplicate window, in envelopes (<c>DEC-097</c>).</summary>
    public int DedupeWindow { get; init; } = DefaultDedupeWindow;

    /// <summary>Whether the configured transport is the in-process channels.</summary>
    public bool IsInProcess => Transport == AgentBusTransport.InProcess;

    /// <summary>
    /// Parses <c>PIQ:Agents:Bus:Transport</c>. An absent value is the in-process default; an unknown value is a
    /// configuration defect rather than a silent fall back to the local transport.
    /// </summary>
    /// <param name="value">Configured value, possibly null.</param>
    /// <returns>The parsed transport.</returns>
    /// <exception cref="InvalidOperationException">The value names no known transport.</exception>
    public static AgentBusTransport ParseTransport(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return AgentBusTransport.InProcess;
        }

        return Enum.TryParse<AgentBusTransport>(value.Trim(), ignoreCase: true, out var transport) &&
               Enum.IsDefined(transport)
            ? transport
            : throw new InvalidOperationException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{SectionName}:Transport '{value}' names no transport. Use 'inprocess' or 'rabbitmq'."));
    }

    /// <summary>
    /// The queue a role's envelope travels on. The in-process transport uses the same names for its queues, so both
    /// transports describe the same topology even though only one has a broker.
    /// </summary>
    /// <param name="role">Role whose queue is named.</param>
    /// <param name="kind">Whether this is the inbox or the replies queue.</param>
    /// <returns>A lower-case queue name under <see cref="QueuePrefix"/>.</returns>
    public string QueueName(PiqAgentRole role, AgentMessageKind kind) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{QueuePrefix}.{role.ToString().ToLowerInvariant()}.{kind.ToString().ToLowerInvariant()}");
}
