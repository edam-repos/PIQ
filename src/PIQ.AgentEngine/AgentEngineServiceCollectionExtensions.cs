using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Channels;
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

        services.TryAddSingleton<IAgentTurnAuditSink, InMemoryAgentTurnAuditSink>();

        services.TryAddSingleton<IAgentChannelRouter>(provider =>
            new AgentChannelRouter(provider.GetRequiredService<AgentOptions>().ChannelCapacity));

        services.TryAddSingleton<AgentTurnExecutor>();
        services.TryAddSingleton<AgentTurnDispatcher>();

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
            ModelClientId = section["ModelClient"] ?? defaults.ModelClientId,
            ChannelCapacity = capacity,
            TurnTimeoutSeconds = timeoutSeconds,
            TemperatureCeiling = ceiling,
            RoleTemperatureCeilings = roleCeilings,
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
