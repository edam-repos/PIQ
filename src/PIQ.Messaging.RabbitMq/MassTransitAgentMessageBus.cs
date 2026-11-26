using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using MassTransit;
using Microsoft.Extensions.Logging;
using PIQ.AgentEngine;
using PIQ.AgentEngine.Bus;
using PIQ.AgentEngine.Channels;
using PIQ.Domain.Security;

namespace PIQ.Messaging.RabbitMq;

/// <summary>
/// The RabbitMQ transport behind <see cref="IAgentMessageBus"/> (<c>WI-0117</c>, <c>DEC-096</c>): MassTransit owns the
/// connection, this class owns the PIQ contract, the queue topology and the duplicate window.
/// </summary>
/// <remarks>
/// <para>
/// <b>Lazy, and never fatal.</b> Nothing connects at construction or at host startup: the first publish or subscription
/// starts the bus. A broker that is down therefore never stops the API, and a host configured for RabbitMQ that cannot
/// reach it reports why on the first use instead of pretending the transport works.
/// </para>
/// <para>
/// <b>Sixteen queues, created up front.</b> A role has an inbox and a replies queue, exactly as the in-process router
/// does (<c>DEC-097</c>). Creating them before the bus starts is what lets a subscription be opened after startup without
/// declaring an endpoint on a running bus, and it keeps the two transports' topology identical.
/// </para>
/// <para>
/// <b>Backpressure, not loss.</b> The endpoint handler writes to a bounded channel; when it is full the handler waits,
/// which holds the broker delivery unacknowledged. A dropped envelope would be a lost agent turn that nothing reports.
/// </para>
/// <para>
/// <b>Disposal.</b> <see cref="DisposeAsync"/> completes every subscription, stops the bus and disposes it, so a stopped
/// host consumes nothing (<c>WI-0045</c>, <c>DEC-071</c>).
/// </para>
/// </remarks>
public sealed class MassTransitAgentMessageBus : IAgentMessageBus, IAsyncDisposable
{
    /// <summary>Stable transport name reported to the host and to a health line.</summary>
    public const string Identifier = "rabbitmq";

    private readonly RabbitMqBusOptions _broker;
    private readonly AgentBusOptions _bus;
    private readonly AgentMessageLedger _ledger;
    private readonly ILogger<MassTransitAgentMessageBus> _logger;
    private readonly Dictionary<(PiqAgentRole Role, AgentMessageKind Kind), Channel<AgentMessageEnvelope>> _queues;
    private readonly SemaphoreSlim _startGate = new(1, 1);

    private IBusControl? _control;
    private string _unavailableReason = string.Empty;
    private bool _disposed;

    /// <summary>Creates the transport without connecting.</summary>
    /// <param name="broker">Broker connection and queue settings.</param>
    /// <param name="bus">Queue namespace and duplicate window.</param>
    /// <param name="agents">Channel bound reused for the local hand-off queues.</param>
    /// <param name="ledger">Bounded duplicate window shared with every subscription.</param>
    /// <param name="logger">Log for a dropped or unroutable message; never carries a credential.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public MassTransitAgentMessageBus(
        RabbitMqBusOptions broker,
        AgentBusOptions bus,
        AgentOptions agents,
        AgentMessageLedger ledger,
        ILogger<MassTransitAgentMessageBus> logger)
    {
        ArgumentNullException.ThrowIfNull(broker);
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(logger);

        _broker = broker;
        _bus = bus;
        _ledger = ledger;
        _logger = logger;

        var channelOptions = new BoundedChannelOptions(agents.ChannelCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false,
            AllowSynchronousContinuations = false,
        };

        _queues = (
                from role in Enum.GetValues<PiqAgentRole>()
                from kind in Enum.GetValues<AgentMessageKind>()
                select (role, kind))
            .ToDictionary(
                key => (key.role, key.kind),
                _ => Channel.CreateBounded<AgentMessageEnvelope>(channelOptions));
    }

    /// <inheritdoc />
    public string TransportName => Identifier;

    /// <inheritdoc />
    public bool IsStarted => _control is not null && !_disposed;

    /// <inheritdoc />
    public string UnavailableReason => _unavailableReason;

    /// <inheritdoc />
    public async ValueTask PublishAsync(AgentMessageEnvelope envelope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ObjectDisposedException.ThrowIf(_disposed, this);

        await EnsureStartedAsync(cancellationToken).ConfigureAwait(false);

        var queueName = _bus.QueueName(envelope.Recipient, envelope.Kind);
        var endpoint = await _control!
            .GetSendEndpoint(new Uri($"queue:{queueName}"))
            .ConfigureAwait(false);

        await endpoint
            .Send(AgentBusWireCodec.ToWire(envelope), cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<AgentMessageEnvelope> SubscribeAsync(
        PiqAgentRole role,
        AgentMessageKind kind,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureStartedAsync(cancellationToken).ConfigureAwait(false);

        await foreach (var envelope in _queues[(role, kind)]
                           .Reader
                           .ReadAllAsync(cancellationToken)
                           .ConfigureAwait(false))
        {
            if (_ledger.TryAdmit(envelope.MessageId))
            {
                yield return envelope;
            }
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        foreach (var queue in _queues.Values)
        {
            queue.Writer.TryComplete();
        }

        var control = _control;
        _control = null;

        if (control is not null)
        {
            try
            {
                await control
                    .StopAsync(TimeSpan.FromSeconds(_broker.ConnectionTimeoutSeconds))
                    .ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Stopping the agent bus failed; the host is shutting down anyway.");
            }

            if (control is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        // The start gate is deliberately not disposed: a shutdown can race an in-flight start, and a waiter whose gate
        // was disposed underneath it would fail with ObjectDisposedException instead of a clean cancellation. A
        // SemaphoreSlim holds no unmanaged handle unless its wait handle was materialised, which this class never does.
    }

    private async Task EnsureStartedAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_control is not null)
        {
            return;
        }

        await _startGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (_control is not null)
            {
                return;
            }

            if (!_broker.HasPassword)
            {
                _unavailableReason =
                    "The RabbitMQ transport has no password. Set RABBITMQ_DEFAULT_PASS in the git-ignored .env " +
                    "(see .env.example) and run 'docker compose up -d'; no credential is compiled into the platform.";

                throw new InvalidOperationException(_unavailableReason);
            }

            var control = Bus.Factory.CreateUsingRabbitMq(configurator =>
            {
                configurator.Host(_broker.BrokerUri, host =>
                {
                    host.Username(_broker.UserName);
                    host.Password(_broker.Password);
                    host.RequestedConnectionTimeout(TimeSpan.FromSeconds(_broker.ConnectionTimeoutSeconds));
                });

                configurator.ConfigureJsonSerializerOptions(options =>
                {
                    options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                    options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;

                    return options;
                });

                foreach (var ((role, kind), _) in _queues)
                {
                    var queueName = _bus.QueueName(role, kind);

                    configurator.ReceiveEndpoint(queueName, endpoint =>
                    {
                        // Durable, non-exclusive, no auto-delete. That is the only topology MassTransit 8.5.7 and
                        // RabbitMQ.Client 7.2.0 can declare on a send path: a non-durable or auto-deleted receive
                        // endpoint makes every later send fail inside the declared-queue topology with a disposed
                        // channel. The broker volume and the queue names are the cleanup story, not auto-delete.
                        endpoint.PrefetchCount = _broker.PrefetchCount;
                        endpoint.Handler<AgentBusWireEnvelope>(context =>
                            DeliverAsync(context.Message, role, kind, context.CancellationToken));
                    });
                }
            });

            try
            {
                await control.StartAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                _unavailableReason =
                    $"The RabbitMQ transport could not start at {_broker.BrokerUri} " +
                    $"(virtual host '{_broker.VirtualHost}'): {exception.GetType().Name}: {exception.Message} " +
                    "Start the compose group with 'docker compose up -d' and check RABBITMQ_DEFAULT_* in .env.";

                if (control is IDisposable disposable)
                {
                    disposable.Dispose();
                }

                throw new InvalidOperationException(_unavailableReason, exception);
            }

            _control = control;
            _unavailableReason = string.Empty;
        }
        finally
        {
            _startGate.Release();
        }
    }

    private async Task DeliverAsync(
        AgentBusWireEnvelope wire,
        PiqAgentRole role,
        AgentMessageKind kind,
        CancellationToken cancellationToken)
    {
        if (!AgentBusWireCodec.TryToEnvelope(wire, out var envelope, out var reason))
        {
            _logger.LogWarning(
                "Agent bus dropped a message for {Role}/{Kind}: {Reason}",
                role,
                kind,
                reason);

            return;
        }

        if (envelope.Recipient != role || envelope.Kind != kind)
        {
            _logger.LogWarning(
                "Agent bus dropped a message addressed to {Recipient}/{MessageKind} that was delivered on the {Role}/{Kind} queue.",
                envelope.Recipient,
                envelope.Kind,
                role,
                kind);

            return;
        }

        await _queues[(role, kind)]
            .Writer
            .WriteAsync(envelope, cancellationToken)
            .ConfigureAwait(false);
    }
}
