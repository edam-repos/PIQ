using System.Globalization;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The rule set a recorded backtest evaluates (<c>WI-0128</c>, <c>DEC-103</c>): a moving-average crossover over recorded
/// closes, long only, with the two windows named.
/// </summary>
/// <remarks>
/// <para>
/// A strategy is a <b>recorded rule set, not a code callback</b>. The parameters are numbers the platform can write down,
/// fingerprint and re-evaluate tomorrow; a delegate would make the result unreproducible and would let a caller smuggle
/// an arbitrary computation behind a route that claims to replay recorded data.
/// </para>
/// <para>
/// The rule set is deliberately narrow. It enters when the faster average of recorded closes rises strictly above the
/// slower one and leaves when it falls back to or below it; it is long only and always fully invested, which
/// <see cref="RecordedBacktestResult"/>'s assumptions restate. The narrower the rule, the smaller the claim
/// (<c>DEC-103</c>).
/// </para>
/// </remarks>
public sealed record BacktestRuleSet
{
    /// <summary>Shortest window the platform evaluates: one recorded close is not an average.</summary>
    public const int MinimumWindow = 2;

    /// <summary>Longest window the platform evaluates, so a bounded read can always fill it.</summary>
    public const int MaximumWindow = 200;

    /// <summary>The strategy name that travels with the result and into its fingerprint.</summary>
    public const string StrategyName = "moving-average-crossover";

    private BacktestRuleSet(int fastWindow, int slowWindow)
    {
        FastWindow = fastWindow;
        SlowWindow = slowWindow;
    }

    /// <summary>Recorded sessions the faster average spans.</summary>
    public int FastWindow { get; }

    /// <summary>Recorded sessions the slower average spans; always longer than <see cref="FastWindow"/>.</summary>
    public int SlowWindow { get; }

    /// <summary>Recorded sessions the platform must hold before the first signal exists.</summary>
    public int MinimumSessions => SlowWindow;

    /// <summary>The rule set as the platform reports it (<c>MA-20/MA-50 long-only crossover</c>).</summary>
    public string Label => string.Create(
        CultureInfo.InvariantCulture,
        $"MA-{FastWindow}/MA-{SlowWindow} long-only crossover");

    /// <summary>The rule set the platform evaluates when a caller names none.</summary>
    public static BacktestRuleSet Default { get; } = new(20, 50);

    /// <summary>Validates a requested rule set without throwing, so a route can answer <c>400</c> with the reason.</summary>
    /// <param name="fastWindow">Requested fast window.</param>
    /// <param name="slowWindow">Requested slow window.</param>
    /// <returns>
    /// The rule set the platform would evaluate, or a <c>null</c> rule set and the reason it has none. A short fast window,
    /// a long slow window and a fast window that is not shorter than the slow one are the three refusals: each makes the
    /// crossover either meaningless or unbounded, and clamping would silently evaluate a rule the caller did not ask for.
    /// </returns>
    public static BacktestRuleSetValidation Validate(int fastWindow, int slowWindow)
    {
        if (fastWindow < MinimumWindow)
        {
            return new BacktestRuleSetValidation(
                null,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The fast window must span at least {MinimumWindow} recorded sessions; a window of one session is a close, not an average. Received {fastWindow}."));
        }

        if (slowWindow > MaximumWindow)
        {
            return new BacktestRuleSetValidation(
                null,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The slow window must span at most {MaximumWindow} recorded sessions, the bound a bounded history read can fill. Received {slowWindow}."));
        }

        if (fastWindow >= slowWindow)
        {
            return new BacktestRuleSetValidation(
                null,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The fast window ({fastWindow}) must be shorter than the slow window ({slowWindow}); otherwise the crossover has no direction and the rule set evaluates nothing."));
        }

        return new BacktestRuleSetValidation(new BacktestRuleSet(fastWindow, slowWindow), null);
    }

    /// <summary>Creates a rule set, or throws the named reason it is not evaluable.</summary>
    /// <param name="fastWindow">Requested fast window.</param>
    /// <param name="slowWindow">Requested slow window.</param>
    /// <returns>The evaluable rule set.</returns>
    /// <exception cref="ArgumentException">The windows are out of bounds or the fast one is not shorter than the slow one.</exception>
    public static BacktestRuleSet Create(int fastWindow, int slowWindow)
    {
        var validation = Validate(fastWindow, slowWindow);

        return validation.RuleSet ?? throw new ArgumentException(validation.Reason, nameof(fastWindow));
    }
}

/// <summary>
/// The outcome of validating a requested <see cref="BacktestRuleSet"/>: the rule set when it is evaluable, or the reason
/// it is not (<c>WI-0128</c>).
/// </summary>
/// <param name="RuleSet">The evaluable rule set, or <c>null</c> when the request was refused.</param>
/// <param name="Reason">Why the request was refused, or <c>null</c> when it was accepted.</param>
public sealed record BacktestRuleSetValidation(BacktestRuleSet? RuleSet, string? Reason)
{
    /// <summary>Whether the rule set can be evaluated.</summary>
    public bool IsValid => RuleSet is not null;
}
