using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Bus;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Collaboration;
using PIQ.AgentEngine.Guardrails;
using PIQ.AgentEngine.Model;
using PIQ.AgentEngine.Roles;
using PIQ.AgentEngine.Runtime;
using PIQ.AgentEngine.Tools;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine;

/// <summary>
/// Composition root for the agent layer (<c>WI-0030</c>): the model seam, its deterministic stub, the per-role bounded
/// channels, the turn executor, the dispatcher and the audit sink.
/// </summary>
/// <remarks>
/// One registration, no package. Swapping the stub for a real runtime is a replacement of
/// <see cref="IAgentModelClient"/> plus the <c>PIQ:Agents:ModelClient</c> value — no consumer of this method changes,
/// because nothing downstream names the implementation (<c>DEC-046</c>).
/// </remarks>
public static class AgentEngineServiceCollectionExtensions
{
    /// <summary>Registers the in-process agent engine.</summary>
    /// <param name="services">Service collection to extend.</param>
    /// <param name="configuration">Application configuration the <c>PIQ:Agents</c> section is read from.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddPiqAgentEngine(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Options are built when the layer is first resolved, not at registration (DEC-011), so a test host can
        // substitute configuration after the container is composed.
        services.AddSingleton(serviceProvider =>
            CreateOptions(serviceProvider.GetRequiredService<IConfiguration>()));

        services.TryAddSingleton(TimeProvider.System);

        // The seam and its stub. A provider-backed client replaces exactly this line.
        services.TryAddSingleton<IAgentModelClient, DeterministicAgentModelClient>();

        services.TryAddSingleton<InMemoryAgentTurnAuditSink>();
        services.TryAddSingleton<IAgentTurnAuditSink>(provider => provider.GetRequiredService<InMemoryAgentTurnAuditSink>());
        services.TryAddSingleton<IAgentTurnReader>(provider => provider.GetRequiredService<InMemoryAgentTurnAuditSink>());
        services.TryAddSingleton<IAgentCollaborationAuditSink, InMemoryAgentCollaborationAuditSink>();

        services.TryAddSingleton<IAgentChannelRouter>(provider =>
            new AgentChannelRouter(provider.GetRequiredService<AgentOptions>().ChannelCapacity));

        // The message bus (WAVE-2.1): a PIQ-owned contract whose default implementation is the in-process channels.
        // A host configured for RabbitMQ replaces exactly this registration with the broker transport (DEC-096,
        // DEC-097); nothing above this line knows which one it got.
        services.TryAddSingleton(serviceProvider => CreateBusOptions(serviceProvider.GetRequiredService<IConfiguration>()));
        services.TryAddSingleton(serviceProvider =>
            new AgentMessageLedger(serviceProvider.GetRequiredService<AgentBusOptions>().DedupeWindow));
        services.TryAddSingleton<IAgentMessageBus>(provider =>
            new InProcessAgentMessageBus(
                provider.GetRequiredService<IAgentChannelRouter>(),
                provider.GetRequiredService<AgentMessageLedger>()));

        services.TryAddSingleton(provider =>
            new AgentTurnBudget(
                provider.GetRequiredService<AgentOptions>().TurnBudgetWindowSeconds,
                provider.GetRequiredService<AgentOptions>().TurnBudgetTurns,
                provider.GetRequiredService<AgentOptions>().RoleTurnBudgets,
                provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<AgentTurnExecutor>();
        services.TryAddSingleton<AgentTurnDispatcher>();
        services.TryAddSingleton<AgentBusTurnPump>();
        services.TryAddSingleton<AgentCollaborationCoordinator>();

        // The eight role contracts (WI-0031): the instruction and the tool set each role runs under. Singleton, so two
        // turns of one role can never see two different prompts.
        services.TryAddSingleton<IAgentRoleCatalog>(_ => AgentRoleCatalog.Default);

        // The read tools an agent may call, each reading through the existing repositories of the request's unit of work.
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IAgentReadTool, ReadThesisTool>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IAgentReadTool, ReadMetricsTool>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IAgentReadTool, ReadEventsTool>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IAgentReadTool, ReadAttributionTool>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IAgentReadTool, ReadMemoryTool>());

        // The guardrail (WI-0032): a toolbox of read tools only, and the middleware every call crosses. Both are scoped
        // because a tool reads through the request's unit of work; nothing holds a DbContext for the process lifetime.
        services.TryAddScoped<IAgentToolbox>(provider =>
            new ReadOnlyAgentToolbox(provider.GetServices<IAgentReadTool>()));

        services.TryAddScoped<GuardrailedAgentToolRunner>();

        return services;
    }

    /// <summary>
    /// Reads <c>PIQ:Agents</c> into <see cref="AgentOptions"/>, refusing values that would produce an engine nobody can
    /// reason about instead of silently substituting a default.
    /// </summary>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The bound options.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// <c>PIQ:Agents:Channels:Capacity</c> is not positive, or <c>PIQ:Agents:TurnTimeoutSeconds</c>,
    /// <c>PIQ:Agents:TemperatureCeiling</c> or a per-role ceiling is negative.
    /// </exception>
    public static AgentOptions CreateOptions(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(AgentOptions.SectionName);
        var defaults = new AgentOptions();

        var capacity = section.GetValue("Channels:Capacity", defaults.ChannelCapacity);
        if (capacity <= 0)
        {
            throw new InvalidOperationException(
                $"{AgentOptions.SectionName}:Channels:Capacity must be positive: a zero-capacity queue would deadlock the first envelope it was given, and an unbounded one lets a runaway producer exhaust memory.");
        }

        var timeoutSeconds = section.GetValue("TurnTimeoutSeconds", defaults.TurnTimeoutSeconds);
        if (timeoutSeconds < 0)
        {
            throw new InvalidOperationException(
                $"{AgentOptions.SectionName}:TurnTimeoutSeconds must not be negative: 0 means the caller's token is the only bound.");
        }

        var collaborationTimeoutSeconds = section.GetValue(
            "CollaborationTimeoutSeconds",
            defaults.CollaborationTimeoutSeconds);

        if (collaborationTimeoutSeconds < 0)
        {
            throw new InvalidOperationException(
                $"{AgentOptions.SectionName}:CollaborationTimeoutSeconds must not be negative: 0 means only the caller's token bounds a negotiation round.");
        }

        // WAVE-6.1 (WI-0307): the per-role turn budget. A window or allowance that is not positive is refused here rather
        // than producing a budget that admits nothing or everything.
        var windowSeconds = section.GetValue("TurnBudget:WindowSeconds", defaults.TurnBudgetWindowSeconds);
        var budgetTurns = section.GetValue("TurnBudget:Turns", defaults.TurnBudgetTurns);
        if (windowSeconds <= 0)
        {
            throw new InvalidOperationException($"{AgentOptions.SectionName}:TurnBudget:WindowSeconds must be positive: a window of zero would reset the budget on every turn.");
        }

        if (budgetTurns <= 0)
        {
            throw new InvalidOperationException($"{AgentOptions.SectionName}:TurnBudget:Turns must be positive: an allowance of zero would refuse every turn without saying why.");
        }

        var roleBudgets = new Dictionary<PiqAgentRole, int>();
        foreach (var child in section.GetSection("TurnBudget:Roles").GetChildren())
        {
            if (!Enum.TryParse<PiqAgentRole>(child.Key, ignoreCase: true, out var budgetRole))
            {
                throw new InvalidOperationException($"{AgentOptions.SectionName}:TurnBudget:Roles:{child.Key} does not name an agent role.");
            }

            if (!int.TryParse(child.Value, out var parsedAllowance) || parsedAllowance <= 0)
            {
                throw new InvalidOperationException($"{AgentOptions.SectionName}:TurnBudget:Roles:{child.Key} must be a positive integer.");
            }

            roleBudgets[budgetRole] = parsedAllowance;
        }

        var ceiling = section.GetValue("TemperatureCeiling", defaults.TemperatureCeiling);
        EnsureNotNegative(ceiling, $"{AgentOptions.SectionName}:TemperatureCeiling");

        var roleCeilings = new Dictionary<PiqAgentRole, decimal>();
        foreach (var child in section.GetSection("TemperatureCeilings").GetChildren())
        {
            if (!Enum.TryParse<PiqAgentRole>(child.Key, ignoreCase: true, out var role))
            {
                throw new InvalidOperationException(
                    $"{AgentOptions.SectionName}:TemperatureCeilings:{child.Key} does not name an agent role.");
            }

            var roleCeiling = decimal.TryParse(
                child.Value,
                System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture,
                out var parsed)
                ? parsed
                : throw new InvalidOperationException(
                    $"{AgentOptions.SectionName}:TemperatureCeilings:{child.Key} must be a number.");

            EnsureNotNegative(roleCeiling, $"{AgentOptions.SectionName}:TemperatureCeilings:{child.Key}");

            roleCeilings[role] = roleCeiling;
        }

        return new AgentOptions
        {
            Enabled = section.GetValue("Enabled", defaults.Enabled),
            TurnLoopEnabled = section.GetValue("TurnLoop", defaults.TurnLoopEnabled),
            TurnBudgetWindowSeconds = windowSeconds,
            TurnBudgetTurns = budgetTurns,
            RoleTurnBudgets = roleBudgets,
            ModelClientId = section["ModelClient"] ?? defaults.ModelClientId,
            ChannelCapacity = capacity,
            TurnTimeoutSeconds = timeoutSeconds,
            CollaborationTimeoutSeconds = collaborationTimeoutSeconds,
            TemperatureCeiling = ceiling,
            RoleTemperatureCeilings = roleCeilings,
        };
    }

    /// <summary>
    /// Reads <c>PIQ:Agents:Bus</c> into <see cref="AgentBusOptions"/>, refusing a transport nobody implements, a queue
    /// prefix that is not a broker-safe name, or a duplicate window that remembers nothing.
    /// </summary>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The bound bus options.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// The transport name is unknown, the queue prefix is blank or unsafe, or the duplicate window is not positive.
    /// </exception>
    public static AgentBusOptions CreateBusOptions(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(AgentBusOptions.SectionName);
        var defaults = new AgentBusOptions();

        var transport = AgentBusOptions.ParseTransport(section["Transport"]);
        var queuePrefix = section["QueuePrefix"] ?? defaults.QueuePrefix;

        if (string.IsNullOrWhiteSpace(queuePrefix) ||
            queuePrefix.Length > 100 ||
            queuePrefix.Any(character => !(char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '_')))
        {
            throw new InvalidOperationException(
                $"{AgentBusOptions.SectionName}:QueuePrefix must be 1-100 characters of letters, digits, '.', '-' or '_' so it is a valid broker queue name.");
        }

        var dedupeWindow = section.GetValue("DedupeWindow", defaults.DedupeWindow);
        if (dedupeWindow <= 0)
        {
            throw new InvalidOperationException(
                $"{AgentBusOptions.SectionName}:DedupeWindow must be positive: a window of zero would admit every redelivery as a new envelope.");
        }

        return new AgentBusOptions
        {
            Transport = transport,
            QueuePrefix = queuePrefix,
            DedupeWindow = dedupeWindow,
        };
    }

    private static void EnsureNotNegative(decimal value, string key)
    {
        if (value < 0m)
        {
            throw new InvalidOperationException($"{key} must not be negative.");
        }
    }
}
