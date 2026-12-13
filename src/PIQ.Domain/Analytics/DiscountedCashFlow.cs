using System.Globalization;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One cell of the discounted cash flow's sensitivity grid (<c>WAVE-4.4</c>, <c>WI-0245</c>): the discount rate and terminal
/// growth rate that produced it, the per-share value, and its measured change against the base cell.
/// </summary>
/// <param name="DiscountDeltaBasisPoints">How far the discount rate moved from the scenario's, in basis points.</param>
/// <param name="TerminalGrowthDeltaBasisPoints">How far the terminal growth rate moved, in basis points.</param>
/// <param name="DiscountRate">The rate this cell discounted at.</param>
/// <param name="TerminalGrowthRate">The terminal growth rate this cell used.</param>
/// <param name="PerShareValue">The per-share value, or <c>null</c> when the cell has no finite value.</param>
/// <param name="ChangePercent">
/// The measured percentage change against the base cell, or <c>null</c> for the base cell itself or when either value is
/// absent.
/// </param>
/// <param name="IsBaseCell">Whether this is the cell the scenario itself reports.</param>
/// <param name="Absence">Why the cell has no value, or <c>null</c> when it does.</param>
public sealed record DiscountedCashFlowSensitivityCell(
    int DiscountDeltaBasisPoints,
    int TerminalGrowthDeltaBasisPoints,
    decimal DiscountRate,
    decimal TerminalGrowthRate,
    decimal? PerShareValue,
    decimal? ChangePercent,
    bool IsBaseCell,
    string? Absence);

/// <summary>
/// The nine-cell grid that must accompany a discounted cash flow's point output (<c>WAVE-4.4</c>, <c>WI-0245</c>, PIQ 09
/// §3.1): the discount rate ±100 basis points against the terminal growth rate ±50 basis points, each cell's measured change
/// against the base, and the four single-input moves the document's "20% to 30%" claim is about.
/// </summary>
/// <param name="Cells">The nine cells, in discount-then-terminal order.</param>
/// <param name="AssessableCells">How many cells produced a value.</param>
/// <param name="BasePerShareValue">The base cell's per-share value, which is the scenario's own value.</param>
/// <param name="MinimumChangePercent">The most negative measured change, when any cell moved.</param>
/// <param name="MaximumChangePercent">The most positive measured change, when any cell moved.</param>
/// <param name="ChangeAtHigherDiscountPercent">The measured change at <c>r + 100</c> bp, holding terminal growth.</param>
/// <param name="ChangeAtLowerDiscountPercent">The measured change at <c>r − 100</c> bp, holding terminal growth.</param>
/// <param name="ChangeAtHigherTerminalPercent">The measured change at <c>g_term + 50</c> bp, holding the discount rate.</param>
/// <param name="ChangeAtLowerTerminalPercent">The measured change at <c>g_term − 50</c> bp, holding the discount rate.</param>
/// <param name="Note">What was measured, in the platform's words — never the document's claim restated as fact.</param>
public sealed record DiscountedCashFlowSensitivity(
    IReadOnlyList<DiscountedCashFlowSensitivityCell> Cells,
    int AssessableCells,
    decimal? BasePerShareValue,
    decimal? MinimumChangePercent,
    decimal? MaximumChangePercent,
    decimal? ChangeAtHigherDiscountPercent,
    decimal? ChangeAtLowerDiscountPercent,
    decimal? ChangeAtHigherTerminalPercent,
    decimal? ChangeAtLowerTerminalPercent,
    string Note);

/// <summary>
/// One scenario's discounted cash flow (<c>WAVE-4.4</c>, <c>WI-0245</c>, PIQ 09 §3.1): the projected free cash flows, the
/// Gordon terminal value, their present values, the enterprise value and the per-share value — or the reason there is none.
/// </summary>
/// <param name="Kind">Which authored case this is.</param>
/// <param name="Probability">The authored probability, carried so the composite does not have to look it up.</param>
/// <param name="GrowthRate">The authored growth rate the forecast compounded by.</param>
/// <param name="DiscountRate">The authored discount rate.</param>
/// <param name="FinalYearCashFlow">Free cash flow in the final projected year, or <c>null</c>.</param>
/// <param name="PresentValueOfForecast">Present value of the projected flows, or <c>null</c>.</param>
/// <param name="TerminalValue">The undiscounted Gordon terminal value at the horizon, or <c>null</c>.</param>
/// <param name="PresentValueOfTerminal">The terminal value discounted to today, or <c>null</c>.</param>
/// <param name="EnterpriseValue">The sum of the two present values, or <c>null</c>.</param>
/// <param name="PerShareValue">The enterprise value divided by the share count, or <c>null</c>.</param>
/// <param name="Absence">Why the scenario has no value, or <c>null</c> when it has one.</param>
/// <param name="Sensitivity">The nine-cell grid, or <c>null</c> when the scenario itself is absent.</param>
public sealed record DiscountedCashFlowScenarioValue(
    ValuationScenarioKind Kind,
    decimal Probability,
    decimal GrowthRate,
    decimal DiscountRate,
    decimal? FinalYearCashFlow,
    decimal? PresentValueOfForecast,
    decimal? TerminalValue,
    decimal? PresentValueOfTerminal,
    decimal? EnterpriseValue,
    decimal? PerShareValue,
    string? Absence,
    DiscountedCashFlowSensitivity? Sensitivity)
{
    /// <summary>Whether the scenario produced a value.</summary>
    public bool IsAssessable => Absence is null;
}

/// <summary>
/// The discounted cash flow of one opportunity (<c>WAVE-4.4</c>, <c>WI-0245</c>, PIQ 09 §3.1): one value per authored
/// scenario, each with its own measured sensitivity grid, over the record's trailing-twelve-month free cash flow.
/// </summary>
/// <param name="Method">The method identifier, from <see cref="ValuationMethods"/>.</param>
/// <param name="FreeCashFlow">The trailing-twelve-month free cash flow the forecast starts from, or <c>null</c>.</param>
/// <param name="SharesOutstanding">The share count the per-share value divides by, or <c>null</c>.</param>
/// <param name="SharesSource">Which source the share count came from, or <c>null</c>.</param>
/// <param name="HorizonYears">The authored projection horizon.</param>
/// <param name="TerminalGrowthRate">The authored terminal growth rate.</param>
/// <param name="Scenarios">One row per authored scenario, in <see cref="ValuationScenarioKind"/> order.</param>
/// <param name="Basis">The record facts and the set version the numbers came from.</param>
/// <param name="Note">What the method is, and what it is not.</param>
public sealed record DiscountedCashFlowModel(
    string Method,
    decimal? FreeCashFlow,
    decimal? SharesOutstanding,
    string? SharesSource,
    int HorizonYears,
    decimal TerminalGrowthRate,
    IReadOnlyList<DiscountedCashFlowScenarioValue> Scenarios,
    string Basis,
    string Note);

/// <summary>
/// PIQ 09 §3.1's discounted cash flow, per authored scenario, with the sensitivity grid the document says must accompany a
/// point output (<c>WAVE-4.4</c>, <c>WI-0245</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>The arithmetic is the document's.</b> <c>FCF_t = FCF_0 × (1 + g)^t</c>, its present value at the scenario's
/// discount rate, plus a Gordon terminal value <c>FCF_n × (1 + g_term) / (r − g_term)</c> discounted to today, divided by
/// the share count. Every input is either a recorded fact or an authored number (<c>DEC-181</c>); the platform chooses none.
/// </para>
/// <para>
/// <b>The document's simplification is named, not hidden.</b> §3.2 divides the <em>firm's</em> discounted free cash flow by
/// the share count directly, with no net-debt bridge from enterprise value to equity value. That is the formula the
/// platform implements — a bridge would be a different method and needs its own decision — and
/// <see cref="SimplificationNote"/> travels in the answer so a reader can see it.
/// </para>
/// <para>
/// <b>Sensitivity is measured, never asserted.</b> The grid is ±100 basis points on the discount rate against ±50 on the
/// terminal growth rate; each cell reports its value and its measured change against the base cell, and a cell whose
/// discount rate has fallen to or below its terminal growth rate is an <em>absence with its reason</em> rather than a large
/// number. The document's claim that such a move changes the value "by 20% to 30%" is a claim about one input set
/// (§3.1); the answer reports the four single-input moves it actually measured.
/// </para>
/// <para>
/// <b>Rounding happens once, here.</b> The projection and the discounting carry full decimal precision; the served values are
/// rounded to four decimal places at the boundary (<see cref="ValueDecimalPlaces"/>), and percentages to
/// <see cref="PercentDecimalPlaces"/>. No intermediate step is rounded.
/// </para>
/// </remarks>
public static class DiscountedCashFlowCalculator
{
    /// <summary>Basis-point step the discount rate is moved by in the grid.</summary>
    public const int DiscountStepBasisPoints = 100;

    /// <summary>Basis-point step the terminal growth rate is moved by in the grid.</summary>
    public const int TerminalGrowthStepBasisPoints = 50;

    /// <summary>Decimal places a served money value carries.</summary>
    public const int ValueDecimalPlaces = 4;

    /// <summary>Decimal places a served percentage carries.</summary>
    public const int PercentDecimalPlaces = 4;

    /// <summary>Shortest horizon the document's arithmetic is defined over.</summary>
    public const int MinimumHorizonYears = 1;

    /// <summary>Longest horizon the document states.</summary>
    public const int MaximumHorizonYears = 15;

    /// <summary>Cells the grid holds: three discount rates against three terminal growth rates.</summary>
    public const int GridCellCount = 9;

    /// <summary>
    /// The formula's inherited simplification, stated once so no caller paraphrases it away: PIQ 09 §3.2 divides the firm's
    /// discounted free cash flow by the share count without a net-debt bridge.
    /// </summary>
    public const string SimplificationNote =
        "PIQ 09 §3.2 divides the firm's discounted free cash flow by the share count directly: the served value is an " +
        "enterprise value treated as equity value, with no net-debt bridge. The platform implements the document's formula " +
        "as written and names the simplification rather than quietly adding a bridge, which would be a different method.";

    /// <summary>What the method is, and what it is not, stated with every answer.</summary>
    public const string MethodNote =
        "A discounted cash flow is arithmetic over the authored parameters and the recorded free cash flow: it is not a " +
        "prediction, a target price or a recommendation, and the sensitivity grid states how much the arithmetic moves when " +
        "its inputs move.";

    /// <summary>
    /// Computes the discounted cash flow for every authored scenario, each with its own sensitivity grid.
    /// </summary>
    /// <param name="inputs">The record's aggregates and the authored set.</param>
    /// <returns>One value or named absence per scenario, with the grid where a value exists.</returns>
    /// <exception cref="ArgumentNullException">The inputs are null.</exception>
    public static DiscountedCashFlowModel Compute(ValuationMethodInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        var aggregates = inputs.Aggregates;
        var freeCashFlow = aggregates.FreeCashFlow;
        var shares = aggregates.SharesOutstanding;
        var sharedAbsence = BlockingAbsence(inputs);

        var scenarios = inputs.Scenarios
            .OrderBy(scenario => scenario.Kind)
            .Select(scenario => Value(inputs, scenario, sharedAbsence))
            .ToArray();

        return new DiscountedCashFlowModel(
            ValuationMethods.DiscountedCashFlow,
            freeCashFlow is > 0m ? Round(freeCashFlow!.Value, ValueDecimalPlaces) : null,
            shares is > 0m ? Round(shares!.Value, ValueDecimalPlaces) : null,
            aggregates.SharesSource,
            inputs.HorizonYears,
            inputs.TerminalGrowthRate,
            scenarios,
            inputs.Basis,
            $"{MethodNote} {SimplificationNote}");
    }

    /// <summary>
    /// The reason no scenario can produce a value — a missing or non-positive base, a missing share count, or a horizon
    /// outside the document's band — or <c>null</c> when the scenarios can.
    /// </summary>
    /// <param name="inputs">The inputs to inspect.</param>
    /// <returns>The shared absence, or <c>null</c>.</returns>
    public static string? BlockingAbsence(ValuationMethodInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        if (inputs.Aggregates.FreeCashFlow is not > 0m)
        {
            return "The record holds no positive trailing-twelve-month free cash flow, so a discounted cash flow has no " +
                   "base to project: a non-positive base would compound a number the record does not support.";
        }

        if (inputs.Aggregates.SharesOutstanding is not > 0m)
        {
            return "No share count is recorded — neither a filed count nor net income ÷ earnings per share — so the " +
                   "discounted cash flow cannot be converted to a per-share value.";
        }

        if (inputs.HorizonYears is < MinimumHorizonYears or > MaximumHorizonYears)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"The authored horizon of {inputs.HorizonYears} year(s) is outside the {MinimumHorizonYears}–{MaximumHorizonYears} years PIQ 09 §3.2 states, so the projection is not defined.");
        }

        return null;
    }

    private static DiscountedCashFlowScenarioValue Value(
        ValuationMethodInputs inputs,
        ValuationScenarioParameters scenario,
        string? sharedAbsence)
    {
        var absence = sharedAbsence ?? RateAbsence(scenario, inputs.TerminalGrowthRate);

        if (absence is not null)
        {
            return new DiscountedCashFlowScenarioValue(
                scenario.Kind,
                scenario.Probability,
                scenario.GrowthRate,
                scenario.DiscountRate,
                null,
                null,
                null,
                null,
                null,
                null,
                absence,
                null);
        }

        var freeCashFlow = inputs.Aggregates.FreeCashFlow!.Value;
        var shares = inputs.Aggregates.SharesOutstanding!.Value;
        var projection = Project(
            freeCashFlow,
            scenario.GrowthRate,
            scenario.DiscountRate,
            inputs.TerminalGrowthRate,
            inputs.HorizonYears);

        var perShare = projection.EnterpriseValue / shares;

        return new DiscountedCashFlowScenarioValue(
            scenario.Kind,
            scenario.Probability,
            scenario.GrowthRate,
            scenario.DiscountRate,
            Round(projection.FinalYearCashFlow, ValueDecimalPlaces),
            Round(projection.PresentValueOfForecast, ValueDecimalPlaces),
            Round(projection.TerminalValue, ValueDecimalPlaces),
            Round(projection.PresentValueOfTerminal, ValueDecimalPlaces),
            Round(projection.EnterpriseValue, ValueDecimalPlaces),
            Round(perShare, ValueDecimalPlaces),
            null,
            Sensitivity(freeCashFlow, shares, scenario, inputs.TerminalGrowthRate, inputs.HorizonYears));
    }

    private static string? RateAbsence(ValuationScenarioParameters scenario, decimal terminalGrowthRate) =>
        scenario.DiscountRate <= terminalGrowthRate
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"The {scenario.Kind} scenario discounts at {scenario.DiscountRate:0.000000} while the terminal growth rate is {terminalGrowthRate:0.000000}: a terminal value divides by the difference, so a discount rate at or below it has no finite value.")
            : null;

    /// <summary>
    /// Projects the flows and discounts them, in full decimal precision. The power is a repeated multiplication rather than a
    /// floating-point exponent, so the discount factors are exact in decimal.
    /// </summary>
    private static (decimal FinalYearCashFlow, decimal PresentValueOfForecast, decimal TerminalValue,
        decimal PresentValueOfTerminal, decimal EnterpriseValue) Project(
        decimal freeCashFlow,
        decimal growthRate,
        decimal discountRate,
        decimal terminalGrowthRate,
        int horizonYears)
    {
        var presentValue = 0m;
        var cashFlow = freeCashFlow;

        for (var year = 1; year <= horizonYears; year++)
        {
            cashFlow *= 1m + growthRate;
            presentValue += cashFlow / Power(1m + discountRate, year);
        }

        var terminalValue = cashFlow * (1m + terminalGrowthRate) / (discountRate - terminalGrowthRate);
        var presentValueOfTerminal = terminalValue / Power(1m + discountRate, horizonYears);

        return (cashFlow, presentValue, terminalValue, presentValueOfTerminal, presentValue + presentValueOfTerminal);
    }

    private static DiscountedCashFlowSensitivity Sensitivity(
        decimal freeCashFlow,
        decimal shares,
        ValuationScenarioParameters scenario,
        decimal terminalGrowthRate,
        int horizonYears)
    {
        var cells = new List<DiscountedCashFlowSensitivityCell>(GridCellCount);
        var baseValue = (decimal?)null;

        foreach (var discountDelta in new[] { -DiscountStepBasisPoints, 0, DiscountStepBasisPoints })
        {
            foreach (var terminalDelta in new[] { -TerminalGrowthStepBasisPoints, 0, TerminalGrowthStepBasisPoints })
            {
                var discountRate = scenario.DiscountRate + (discountDelta / 10_000m);
                var terminal = terminalGrowthRate + (terminalDelta / 10_000m);
                var isBase = discountDelta == 0 && terminalDelta == 0;

                if (discountRate <= terminal)
                {
                    cells.Add(new(
                        discountDelta,
                        terminalDelta,
                        discountRate,
                        terminal,
                        null,
                        null,
                        isBase,
                        string.Create(
                            CultureInfo.InvariantCulture,
                            $"No finite value at a {discountRate:0.0000} discount rate against {terminal:0.0000} terminal growth: the terminal value divides by their difference.")));
                    continue;
                }

                var projection = Project(freeCashFlow, scenario.GrowthRate, discountRate, terminal, horizonYears);
                var value = Round(projection.EnterpriseValue / shares, ValueDecimalPlaces);

                if (isBase)
                {
                    baseValue = value;
                }

                cells.Add(new(discountDelta, terminalDelta, discountRate, terminal, value, null, isBase, null));
            }
        }

        // The changes are measured against the base cell, which is the scenario's own value — computed here, not re-read,
        // so a reader can see that the base cell and the reported value are one number.
        var measured = cells
            .Select(cell => cell.IsBaseCell
                ? cell with { ChangePercent = 0m }
                : cell with
                {
                    ChangePercent = ChangePercent(cell.PerShareValue, baseValue),
                })
            .ToArray();

        var changes = measured
            .Where(cell => !cell.IsBaseCell && cell.ChangePercent is not null)
            .Select(cell => cell.ChangePercent!.Value)
            .ToArray();

        var assessable = measured.Count(cell => cell.PerShareValue is not null);
        var minimum = changes.Length == 0 ? (decimal?)null : changes.Min();
        var maximum = changes.Length == 0 ? (decimal?)null : changes.Max();

        var note = changes.Length == 0
            ? string.Format(
                CultureInfo.InvariantCulture,
                "The grid measured {0} of {1} cells: no cell outside the base produced a comparable value, so no spread is " +
                "claimed.",
                assessable,
                GridCellCount)
            : string.Format(
                CultureInfo.InvariantCulture,
                "Nine cells over the discount rate ±{0} basis points and the terminal growth rate ±{1} basis points: {2} " +
                "produced a value, and the per-share value moved between {3:0.####}% and {4:0.####}% against the base cell. " +
                "PIQ 09 §3.1 claims such a move changes the value by 20% to 30%; that is a claim about one input set, and " +
                "this is what this record measured.",
                DiscountStepBasisPoints,
                TerminalGrowthStepBasisPoints,
                assessable,
                minimum!.Value,
                maximum!.Value);

        return new DiscountedCashFlowSensitivity(
            measured,
            assessable,
            baseValue,
            minimum,
            maximum,
            ChangeAt(measured, DiscountStepBasisPoints, 0),
            ChangeAt(measured, -DiscountStepBasisPoints, 0),
            ChangeAt(measured, 0, TerminalGrowthStepBasisPoints),
            ChangeAt(measured, 0, -TerminalGrowthStepBasisPoints),
            note);
    }

    private static decimal? ChangePercent(decimal? value, decimal? baseValue)
    {
        if (value is not { } candidate || baseValue is not { } origin || origin == 0m)
        {
            return null;
        }

        return Round((candidate - origin) / origin * 100m, PercentDecimalPlaces);
    }

    private static decimal? ChangeAt(
        IReadOnlyList<DiscountedCashFlowSensitivityCell> cells,
        int discountDelta,
        int terminalDelta) =>
        cells
            .FirstOrDefault(cell =>
                cell.DiscountDeltaBasisPoints == discountDelta &&
                cell.TerminalGrowthDeltaBasisPoints == terminalDelta)
            ?.ChangePercent;

    private static decimal Power(decimal value, int exponent)
    {
        var result = 1m;

        for (var index = 0; index < exponent; index++)
        {
            result *= value;
        }

        return result;
    }

    private static decimal Round(decimal value, int decimalPlaces) =>
        Math.Round(value, decimalPlaces, MidpointRounding.AwayFromZero);
}
