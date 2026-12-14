using System.Globalization;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Runtime;

/// <summary>
/// The per-role turn budget (<c>WAVE-6.1</c>, <c>WI-0307</c>): how many turns a role may run in one interval, so a burst of
/// published requests cannot run at whatever pace the bus delivers.
/// </summary>
/// <remarks>
/// <para>
/// <b>A fixed window, not a token bucket.</b> The budget counts turns per role per window and resets when the window ends; it is
/// deliberately the simplest rule that bounds a burst, because the number it enforces is a bound rather than a rate claim. A token
/// bucket would smooth a burst the platform does not want smoothed — a refusal is the honest answer to "too many".
/// </para>
/// <para>
/// <b>Refused, recorded, and never silent.</b> A turn over the budget is refused by the executor with a detail that names the window
/// and the allowance, so the audit row says why the role did not answer rather than the request disappearing.
/// </para>
/// <para>
/// <b>Per role, and thread-safe.</b> Eight roles may run at once; each has its own window and count, guarded by one lock because the
/// arithmetic is trivial and a lock is cheaper than the contention a finer-grained scheme would need.
/// </para>
/// </remarks>
public sealed class AgentTurnBudget
{
    /// <summary>Default window: one minute.</summary>
    public const int DefaultWindowSeconds = 60;

    /// <summary>Default allowance: sixty turns per window per role, one per second on average.</summary>
    public const int DefaultTurnsPerWindow = 60;

    private readonly object _gate = new();
    private readonly Dictionary<PiqAgentRole, Window> _windows = new();
    private readonly int _windowSeconds;
    private readonly int _turnsPerWindow;
    private readonly IReadOnlyDictionary<PiqAgentRole, int> _roleTurns;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the budget.</summary>
    /// <param name="windowSeconds">Length of one window, in seconds; must be positive.</param>
    /// <param name="turnsPerWindow">Turns a role may run per window; must be positive.</param>
    /// <param name="roleTurns">Per-role allowances that tighten the default.</param>
    /// <param name="timeProvider">Clock the window is measured by.</param>
    /// <exception cref="ArgumentOutOfRangeException">A window or allowance is not positive.</exception>
    public AgentTurnBudget(
        int windowSeconds,
        int turnsPerWindow,
        IReadOnlyDictionary<PiqAgentRole, int>? roleTurns,
        TimeProvider timeProvider)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(windowSeconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(turnsPerWindow);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _windowSeconds = windowSeconds;
        _turnsPerWindow = turnsPerWindow;
        _roleTurns = roleTurns ?? new Dictionary<PiqAgentRole, int>();
        _timeProvider = timeProvider;
    }

    /// <summary>The allowance a role may spend per window: its own when configured and tighter, otherwise the default.</summary>
    /// <param name="role">Role the turn runs as.</param>
    /// <returns>The effective allowance, never below one.</returns>
    public int AllowanceFor(PiqAgentRole role) =>
        _roleTurns.TryGetValue(role, out var turns) && turns > 0 && turns < _turnsPerWindow
            ? turns
            : _turnsPerWindow;

    /// <summary>
    /// Takes one turn from the role's allowance if the window still has one, recording the spend.
    /// </summary>
    /// <param name="role">Role the turn runs as.</param>
    /// <param name="now">Instant the turn starts.</param>
    /// <returns><c>true</c> when the turn may run; <c>false</c> when the window is spent.</returns>
    public bool TryAcquire(PiqAgentRole role, DateTimeOffset now)
    {
        var windowStart = Now(now);
        var allowance = AllowanceFor(role);

        lock (_gate)
        {
            if (!_windows.TryGetValue(role, out var window) || window.Start != windowStart)
            {
                window = new Window(windowStart, 0);
            }

            if (window.Used >= allowance)
            {
                _windows[role] = window;
                return false;
            }

            _windows[role] = new Window(window.Start, window.Used + 1);
            return true;
        }
    }

    /// <summary>Why the last refusal happened, in the platform's words — the detail a refused turn carries.</summary>
    /// <param name="role">Role the turn would have run as.</param>
    /// <returns>The sentence naming the allowance and the window.</returns>
    public string RefusalDetail(PiqAgentRole role) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"The {role} budget of {AllowanceFor(role)} turn(s) per {_windowSeconds} second(s) ({AgentOptions.SectionName}:TurnBudget) is spent; the turn is refused rather than queued, and the next window admits it again.");

    private DateTimeOffset Now(DateTimeOffset now)
    {
        var seconds = now.ToUnixTimeSeconds();
        var start = seconds - modulo(seconds, _windowSeconds);

        return DateTimeOffset.FromUnixTimeSeconds(start);

        static long modulo(long value, int divisor)
        {
            var remainder = value % divisor;

            return remainder < 0 ? remainder + divisor : remainder;
        }
    }

    private readonly record struct Window(DateTimeOffset Start, int Used);
}
