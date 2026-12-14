using PIQ.Application.Opportunities;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.Application.Analytics;

/// <summary>
/// The inputs the four valuation methods read for one opportunity (<c>WAVE-4.4</c>, <c>DEC-181</c>): the record's aggregates,
/// the current authored set, and — when there is none — the sentence that says so.
/// </summary>
/// <param name="OpportunityId">The opportunity read.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Inputs">The calculator's inputs, or <c>null</c> when the record or the set cannot supply them.</param>
/// <param name="Absence">Why the methods cannot compute, or <c>null</c> when they can.</param>
public sealed record ValuationMethodInputRead(
    Guid OpportunityId,
    string Symbol,
    ValuationMethodInputs? Inputs,
    string? Absence);

/// <summary>
/// Assembles what the four methods read (<c>WAVE-4.4</c>, <c>WI-0245</c>): the one place a calculator's inputs are gathered,
/// so no calculator reaches for a service and no method can quietly choose a parameter.
/// </summary>
public interface IValuationMethodInputService
{
    /// <summary>
    /// Reads the aggregates and the current authored set for one opportunity.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The inputs or the named absence, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<ValuationMethodInputRead?> GetAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the aggregates and one recorded version of the authored set (<c>WAVE-4.7</c>, <c>WI-0290</c>): the read a derived
    /// number needs when it must use the inputs a recorded assessment named rather than whatever is current now.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="version">The set version to read; a superseded version stays readable.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The inputs or the named absence, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<ValuationMethodInputRead?> GetAsync(
        Guid opportunityId,
        int version,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The assembler (<c>WAVE-4.4</c>, <c>WI-0245</c>). It reads and maps; it computes nothing and chooses nothing, because every
/// number a calculator consumes is either a recorded fact or an authored one (<c>DEC-181</c>).
/// </summary>
public sealed class ValuationMethodInputService : IValuationMethodInputService
{
    /// <summary>What the read says when no authored set is recorded.</summary>
    public const string NoSetNote =
        "No authored assumption set is recorded for this opportunity, so the methods have no growth rate, discount rate, " +
        "terminal growth rate or method weight to compute with. The platform states none of these itself: an account " +
        "holding Thesis.Modify authors a set (WAVE-4.3), and every value the methods report names the version it used.";

    private readonly IOpportunityQueryService _opportunities;
    private readonly IValuationInputService _coverage;
    private readonly IValuationAssumptionService _assumptions;

    /// <summary>Creates the assembler.</summary>
    /// <param name="opportunities">Canonical opportunity reads, for the symbol and the existence check.</param>
    /// <param name="coverage">The derived-fact read (<c>WAVE-4.1</c>/<c>4.2</c>).</param>
    /// <param name="assumptions">The authored set read (<c>WAVE-4.3</c>).</param>
    public ValuationMethodInputService(
        IOpportunityQueryService opportunities,
        IValuationInputService coverage,
        IValuationAssumptionService assumptions)
    {
        ArgumentNullException.ThrowIfNull(opportunities);
        ArgumentNullException.ThrowIfNull(coverage);
        ArgumentNullException.ThrowIfNull(assumptions);

        _opportunities = opportunities;
        _coverage = coverage;
        _assumptions = assumptions;
    }

    /// <inheritdoc />
    public async Task<ValuationMethodInputRead?> GetAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _opportunities.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        var set = await _assumptions.GetActiveAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (set is null)
        {
            return new(opportunityId, opportunity.Summary.Symbol, null, NoSetNote);
        }

        var (aggregates, _) = await _coverage
            .ReadAggregatesAsync(opportunityId, opportunity.Summary.Symbol, cancellationToken)
            .ConfigureAwait(false);

        return new(opportunityId, opportunity.Summary.Symbol, Inputs(set, aggregates), null);
    }

    /// <inheritdoc />
    public async Task<ValuationMethodInputRead?> GetAsync(
        Guid opportunityId,
        int version,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _opportunities.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        var read = await _assumptions.GetAsync(opportunityId, version, cancellationToken).ConfigureAwait(false);

        if (read?.Active is not { } set)
        {
            return new(
                opportunityId,
                opportunity.Summary.Symbol,
                null,
                read?.Absence ?? string.Create(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"No assumption set version {version} is recorded for this opportunity, so the inputs a recorded value named cannot be read."));
        }

        var (aggregates, _) = await _coverage
            .ReadAggregatesAsync(opportunityId, opportunity.Summary.Symbol, cancellationToken)
            .ConfigureAwait(false);

        return new(opportunityId, opportunity.Summary.Symbol, Inputs(set, aggregates), null);
    }

    /// <summary>
    /// Maps one set version and the record's aggregates onto the one input record the four methods read (<c>DEC-181</c>).
    /// </summary>
    private static ValuationMethodInputs Inputs(ValuationAssumptionSetModel set, ValuationAggregates aggregates)
    {
        var scenarios = set.Scenarios
            .Where(scenario => ValuationAssumptionRules.TryParseKind(scenario.Kind, out _))
            .Select(scenario =>
            {
                ValuationAssumptionRules.TryParseKind(scenario.Kind, out var kind);

                return new ValuationScenarioParameters(
                    kind,
                    scenario.Probability,
                    scenario.GrowthRate,
                    scenario.DiscountRate,
                    scenario.PeerMultiple,
                    scenario.DividendGrowthRate);
            })
            .ToArray();

        return new ValuationMethodInputs(
            aggregates,
            scenarios,
            set.HorizonYears,
            set.TerminalGrowthRate,
            set.MarginOfSafety,
            set.PreferredEquity,
            set.Intangibles,
            set.PeerMultipleWeight,
            set.DiscountedCashFlowWeight,
            set.DividendDiscountWeight,
            set.Version,
            set.Fingerprint);
    }
}
