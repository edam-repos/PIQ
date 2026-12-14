using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Analytics;

/// <summary>
/// The cup-and-handle detection of one opportunity (<c>WAVE-4.9</c>, <c>WI-0259</c>): the state, the geometry, the projections and
/// the rule set it was measured with, or the named absence saying why it could not be measured.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Detection">The detection.</param>
/// <param name="Note">What a detection is, and what it is not.</param>
public sealed record CupAndHandleRead(
    Guid OpportunityId,
    string Symbol,
    CupAndHandleModel Detection,
    string Note);

/// <summary>
/// Reads the shape over one opportunity's recorded sessions (<c>WAVE-4.9</c>, <c>WI-0259</c>).
/// </summary>
public interface ICupAndHandleService
{
    /// <summary>
    /// Detects the shape over the recorded series, or names why it cannot be measured.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The detection, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<CupAndHandleRead?> GetAsync(Guid opportunityId, CancellationToken cancellationToken = default);
}

/// <summary>
/// PIQ 09 §3.5's detector wired to the record (<c>WAVE-4.9</c>, <c>WI-0259</c>): it reads the most recent sessions the ingestion
/// path stored and hands them to the pure detector with the default rule set. It calls no provider and writes nothing.
/// </summary>
/// <remarks>
/// <b>The pattern is not a valuation input.</b> This service reads bars and nothing else; the valuation's services read the
/// statements, the bars' closes and the authored set. The two never meet, which is what makes the boundary structural
/// (<c>DEC-187</c> point 6).
/// </remarks>
public sealed class CupAndHandleService : ICupAndHandleService
{
    private readonly IOpportunityBarRepository _bars;
    private readonly CupAndHandleRuleSet _rules;

    /// <summary>Creates the service, which measures with the default rule set.</summary>
    /// <param name="bars">The recorded bar reads.</param>
    public CupAndHandleService(IOpportunityBarRepository bars)
        : this(bars, CupAndHandleRuleSet.CreateDefault())
    {
    }

    /// <summary>Creates the service with a named rule set, for a caller that overrides a tolerance.</summary>
    /// <param name="bars">The recorded bar reads.</param>
    /// <param name="rules">The rule set every detection uses.</param>
    public CupAndHandleService(IOpportunityBarRepository bars, CupAndHandleRuleSet rules)
    {
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(rules);

        _bars = bars;
        _rules = rules;
    }

    /// <inheritdoc />
    public async Task<CupAndHandleRead?> GetAsync(Guid opportunityId, CancellationToken cancellationToken = default)
    {
        var window = (int)(_rules.Value(CupAndHandleRuleSet.WindowSessions) ?? 120m);
        var series = await _bars.ReadRecentAsync(opportunityId, window, cancellationToken).ConfigureAwait(false);

        if (series is null)
        {
            return null;
        }

        var bars = series.Bars
            .Select(bar => new CupAndHandleBar(bar.TradingDate, bar.High, bar.Low, bar.Close, bar.Volume))
            .ToArray();

        return new(
            opportunityId,
            series.Symbol,
            CupAndHandleDetector.Compute(bars, _rules),
            CupAndHandleDetector.MethodNote);
    }
}
