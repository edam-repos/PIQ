using PIQ.AgentEngine;
using PIQ.AgentEngine.Bus;
using PIQ.AgentEngine.Roles;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Hosting;

/// <summary>
/// The hosted agent turn loop (<c>WAVE-6.1</c>, <c>WI-0305</c>): one drain per role over the message bus, so a turn actually runs in
/// the host instead of the engine sitting composed and idle.
/// </summary>
/// <remarks>
/// <para>
/// <b>The host hosts; the engine stays host-free.</b> The loop lives here rather than in <c>PIQ.AgentEngine</c> so the engine keeps no
/// dependency on hosting, and the composition root is the one place that decides what runs. The drain itself is the existing
/// <see cref="AgentBusTurnPump"/> — this class only decides when a role runs, which is exactly the decision <c>WI-0122</c> left to a
/// host.
/// </para>
/// <para>
/// <b>A failing turn does not stop a role.</b> The pump's stream ends with an exception when a turn throws; the loop logs it and
/// restarts that role's drain after a bounded exponential backoff, so one bad turn costs one turn rather than the whole role. Shutdown
/// cancels every drain through the host's token.
/// </para>
/// <para>
/// <b>Disabled means idle, not broken.</b> <see cref="AgentOptions.Enabled"/> defaults to false; the loop then logs that it is idle and
/// returns, so a host that has not opted into agent turns starts exactly as it did before this service existed.
/// </para>
/// </remarks>
public sealed class AgentTurnLoopService : BackgroundService
{
    private static readonly TimeSpan InitialBackoff = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan MaximumBackoff = TimeSpan.FromSeconds(30);

    private readonly AgentBusTurnPump _pump;
    private readonly IAgentRoleCatalog _catalog;
    private readonly AgentOptions _options;
    private readonly ILogger<AgentTurnLoopService> _logger;

    /// <summary>Creates the loop.</summary>
    /// <param name="pump">The bus drain, one role at a time.</param>
    /// <param name="catalog">The role contracts whose roles are drained.</param>
    /// <param name="options">The engine switch and bounds.</param>
    /// <param name="logger">Host log.</param>
    public AgentTurnLoopService(
        AgentBusTurnPump pump,
        IAgentRoleCatalog catalog,
        AgentOptions options,
        ILogger<AgentTurnLoopService> logger)
    {
        ArgumentNullException.ThrowIfNull(pump);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _pump = pump;
        _catalog = catalog;
        _options = options;
        _logger = logger;
    }

    /// <summary>Every role the loop drains: the catalog's contracts, in order, without duplicates.</summary>
    /// <param name="catalog">The role catalog.</param>
    /// <returns>The roles to drain.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="catalog"/> is null.</exception>
    public static IReadOnlyList<PiqAgentRole> Roles(IAgentRoleCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        return catalog.Contracts
            .Select(contract => contract.Role)
            .Distinct()
            .ToArray();
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled || !_options.TurnLoopEnabled)
        {
            _logger.LogInformation(
                "The agent turn loop is idle: the engine is disabled or the loop is switched off ({Section}).",
                AgentOptions.SectionName);

            return;
        }

        var roles = Roles(_catalog);

        _logger.LogInformation(
            "The agent turn loop is draining {RoleCount} role(s) with model client {ModelClientId}.",
            roles.Count,
            _options.ModelClientId);

        await Task.WhenAll(roles.Select(role => DrainAsync(role, stoppingToken))).ConfigureAwait(false);
    }

    /// <summary>Drains one role until the host stops, restarting the drain after a bounded backoff when a turn throws.</summary>
    /// <param name="role">Role whose inbox is drained.</param>
    /// <param name="stoppingToken">Host shutdown token.</param>
    /// <returns>A task that completes when the host stops.</returns>
    private async Task DrainAsync(PiqAgentRole role, CancellationToken stoppingToken)
    {
        var backoff = InitialBackoff;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await foreach (var result in _pump
                                   .RunAsync(role, stoppingToken)
                                   .ConfigureAwait(false))
                {
                    backoff = InitialBackoff;

                    _logger.LogInformation(
                        "Role {Role} ran a turn ({Completed}, correlation {CorrelationId}).",
                        role,
                        result.IsCompleted,
                        result.Record.CorrelationId);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "The turn loop for role {Role} stopped on a failed turn; it restarts after {Backoff}.",
                    role,
                    backoff);

                try
                {
                    await Task.Delay(backoff, stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }

                backoff = TimeSpan.FromSeconds(Math.Min(MaximumBackoff.TotalSeconds, backoff.TotalSeconds * 2));
            }
        }
    }
}
