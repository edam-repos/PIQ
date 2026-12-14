using System.Globalization;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The two plan shapes the platform records (<c>WAVE-4.6</c>, <c>WI-0251</c>, <c>DEC-185</c> point 4), as the names that travel
/// in the payload and sit in the table's discriminator.
/// </summary>
public static class ValuationPlanShapes
{
    /// <summary>A ladder of price levels, each with an allocation.</summary>
    public const string Tranches = "Tranches";

    /// <summary>A schedule of equal amounts at a named cadence.</summary>
    public const string Instalments = "Instalments";

    /// <summary>Both shapes, in the order a reader compares them.</summary>
    public static IReadOnlyList<string> All { get; } = [Tranches, Instalments];

    /// <summary>Normalises a submitted shape name, case-insensitively.</summary>
    /// <param name="shape">The submitted name.</param>
    /// <returns>The canonical name, or <c>null</c> when it names neither shape.</returns>
    public static string? Normalize(string? shape)
    {
        var trimmed = shape?.Trim();

        return All.FirstOrDefault(candidate => string.Equals(candidate, trimmed, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// The cadences an instalment plan may name (<c>WAVE-4.6</c>, <c>WI-0251</c>): a named value, never free text, so a reader and a
/// later calculation cannot disagree about what "quarterly" means.
/// </summary>
public static class ValuationPlanCadences
{
    /// <summary>One instalment a month.</summary>
    public const string Monthly = "Monthly";

    /// <summary>One instalment a quarter.</summary>
    public const string Quarterly = "Quarterly";

    /// <summary>One instalment every six months.</summary>
    public const string SemiAnnual = "SemiAnnual";

    /// <summary>One instalment a year.</summary>
    public const string Annual = "Annual";

    /// <summary>Every cadence, in increasing length.</summary>
    public static IReadOnlyList<string> All { get; } = [Monthly, Quarterly, SemiAnnual, Annual];

    /// <summary>Normalises a submitted cadence, case-insensitively.</summary>
    /// <param name="cadence">The submitted name.</param>
    /// <returns>The canonical name, or <c>null</c> when it names none of them.</returns>
    public static string? Normalize(string? cadence)
    {
        var trimmed = cadence?.Trim();

        return All.FirstOrDefault(candidate => string.Equals(candidate, trimmed, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// One rung of a tranche ladder as a caller submits it (<c>WAVE-4.6</c>, <c>WI-0251</c>): every value nullable, because "the
/// analyst did not state it" has to be distinguishable from "the analyst stated zero" (<c>DEC-042</c>).
/// </summary>
/// <param name="AllocationPercent">Share of the plan this rung carries, as a percentage of the whole.</param>
/// <param name="Price">The absolute price level the rung buys at.</param>
/// <param name="DiscountPercent">The discount off the recorded weighted value the price was authored as.</param>
public sealed record ValuationPlanTrancheDraft(decimal? AllocationPercent, decimal? Price, decimal? DiscountPercent);

/// <summary>
/// A staged plan as a caller submits it (<c>WAVE-4.6</c>, <c>WI-0251</c>). This is both the request body and the input to
/// <see cref="ValuationPlanRules"/>, so the API, the service and the tests cannot disagree about the shape of a submission.
/// </summary>
/// <param name="AssessmentId">The recorded assessment the plan was built from; required, and must be the latest one.</param>
/// <param name="Shape"><c>Tranches</c> or <c>Instalments</c>, case-insensitively.</param>
/// <param name="Tranches">The ladder, for the <c>Tranches</c> shape.</param>
/// <param name="InstalmentAmount">The amount each instalment is, for the <c>Instalments</c> shape.</param>
/// <param name="InstalmentCadence">The cadence, one of <see cref="ValuationPlanCadences"/>.</param>
/// <param name="InstalmentCount">How many instalments the schedule holds.</param>
/// <param name="Rationale">Why the plan exists, in the author's words. Required.</param>
public sealed record ValuationExecutionPlanDraft(
    Guid? AssessmentId,
    string? Shape,
    IReadOnlyList<ValuationPlanTrancheDraft>? Tranches,
    decimal? InstalmentAmount,
    string? InstalmentCadence,
    int? InstalmentCount,
    string? Rationale);

/// <summary>Why one part of a plan was refused, and which part it was (<c>WAVE-4.6</c>, <c>WI-0251</c>).</summary>
/// <param name="Parameter">The parameter's path, such as <c>tranches[1].price</c>.</param>
/// <param name="Reason">What is wrong with it, in the platform's words.</param>
public sealed record ValuationPlanRefusal(string Parameter, string Reason);

/// <summary>One accepted rung (<c>WAVE-4.6</c>, <c>WI-0251</c>): the allocation, the absolute price and the authored discount.</summary>
/// <param name="AllocationPercent">Share of the plan the rung carries.</param>
/// <param name="Price">The absolute price level.</param>
/// <param name="DiscountPercent">The discount off the recorded weighted value.</param>
public sealed record ValuationPlanTranche(decimal AllocationPercent, decimal Price, decimal DiscountPercent);

/// <summary>
/// A validated plan submission (<c>WAVE-4.6</c>, <c>WI-0251</c>): the refusals it earned, and — when it earned none — the
/// parsed values.
/// </summary>
public sealed record ValuationPlanValidation(IReadOnlyList<ValuationPlanRefusal> Refusals, ValuationPlanValues? Values)
{
    /// <summary>Whether the submission can be recorded.</summary>
    public bool IsAccepted => Values is not null;

    /// <summary>The single reason a caller is answered with when the submission is refused, or <c>null</c>.</summary>
    public string? Problem => Refusals.Count == 0 ? null : Refusals[0].Reason;
}

/// <summary>The accepted content of one plan (<c>WAVE-4.6</c>, <c>WI-0251</c>).</summary>
/// <param name="Shape">The canonical shape name.</param>
/// <param name="Tranches">The ladder, empty for an instalment plan.</param>
/// <param name="InstalmentAmount">The instalment amount, or <c>null</c> for a ladder.</param>
/// <param name="InstalmentCadence">The canonical cadence, or <c>null</c> for a ladder.</param>
/// <param name="InstalmentCount">The instalment count, or <c>null</c> for a ladder.</param>
public sealed record ValuationPlanValues(
    string Shape,
    IReadOnlyList<ValuationPlanTranche> Tranches,
    decimal? InstalmentAmount,
    string? InstalmentCadence,
    int? InstalmentCount);

/// <summary>
/// The rules a staged plan has to satisfy before it is recorded (<c>WAVE-4.6</c>, <c>WI-0251</c>, <c>DEC-185</c>). A pure
/// function of the submission and the recorded weighted value, so the API, the service and the tests cannot disagree about what
/// a valid plan is.
/// </summary>
/// <remarks>
/// <para>
/// <b>The ladder's prices are discounts and absolutes, and the two must agree.</b> Each rung carries the discount the analyst
/// thought in (20% / 25% / 30% off the weighted value) and the absolute price the record must state; a rung whose price is not
/// the recorded weighted value less its discount within <see cref="PriceTolerance"/> is refused, naming the rung and the price
/// the discount implies.
/// </para>
/// <para>
/// <b>A plan is complete or it is not a plan.</b> The allocations sum to 100 within <see cref="AllocationTolerance"/> (a plan
/// that deploys 90% of the intent is refused, naming the sum), the prices are positive and strictly descending, a cadence is one
/// of the named values, and a count is positive. Nothing is defaulted and nothing is inferred (<c>D6</c>).
/// </para>
/// <para>
/// <b>Nothing executes.</b> The statement that the platform places no order and holds no position is a constant of this type and
/// is stored on the row; there is no broker, no order and no fill in the shape at all (<c>D9</c>).
/// </para>
/// </remarks>
public static class ValuationPlanRules
{
    /// <summary>Tolerance inside which a ladder's allocations count as summing to 100.</summary>
    public const decimal AllocationTolerance = 0.0001m;

    /// <summary>Tolerance inside which an authored price counts as the weighted value less its discount.</summary>
    public const decimal PriceTolerance = 0.0001m;

    /// <summary>The percentage a ladder's allocations must sum to.</summary>
    public const decimal FullAllocationPercent = 100m;

    /// <summary>Longest rationale accepted, matching the column.</summary>
    public const int MaximumRationaleLength = 1024;

    /// <summary>Longest cadence accepted, matching the column.</summary>
    public const int MaximumCadenceLength = 32;

    /// <summary>
    /// The statement every plan carries as a stored field: the platform places no order, routes nothing and holds no position
    /// (<c>DEC-185</c> point 8).
    /// </summary>
    public const string NotAnOrderStatement =
        "This plan is a record of intention, not an order: the platform places no order, routes nothing to a broker, holds no " +
        "position and simulates no fill.";

    /// <summary>What a plan is, and what it is not, stated with every answer.</summary>
    public const string MethodNote =
        "A staged plan is an intention with an author and an instant: a tranche ladder or an instalment schedule authored over " +
        "the recorded assessment. Nothing executes it — there is no order, no broker, no fill and no position — and the " +
        "platform recommends nothing.";

    /// <summary>
    /// Validates a plan submission against the recorded weighted value its rungs are discounted from.
    /// </summary>
    /// <param name="draft">The submission, or <c>null</c> when the body was empty.</param>
    /// <param name="weightedValue">The assessment's recorded weighted value, or <c>null</c> when it assessed nothing.</param>
    /// <returns>The refusals and, when there are none, the accepted values.</returns>
    public static ValuationPlanValidation Validate(ValuationExecutionPlanDraft? draft, decimal? weightedValue)
    {
        var refusals = new List<ValuationPlanRefusal>();

        if (draft is null)
        {
            refusals.Add(new("plan", "No plan was submitted."));
            return new(refusals, null);
        }

        if (draft.AssessmentId is null || draft.AssessmentId == Guid.Empty)
        {
            refusals.Add(new("assessmentId",
                "A plan names the recorded assessment it was built from: a plan whose inputs nobody can point at is a wish."));
        }

        var rationale = draft.Rationale?.Trim() ?? string.Empty;

        if (rationale.Length == 0)
        {
            refusals.Add(new("rationale",
                "Every plan records why it exists: an intention nobody explained cannot be audited, and the row is immutable once written."));
        }
        else if (rationale.Length > MaximumRationaleLength)
        {
            refusals.Add(new("rationale", $"A plan's rationale may be at most {MaximumRationaleLength} characters."));
        }

        var shape = ValuationPlanShapes.Normalize(draft.Shape);

        if (shape is null)
        {
            refusals.Add(new("shape",
                $"'{draft.Shape}' is not a plan shape. {ValuationPlanShapes.Tranches} or {ValuationPlanShapes.Instalments}."));
            return new(refusals, null);
        }

        if (shape == ValuationPlanShapes.Tranches)
        {
            var tranches = ValidateTranches(draft, weightedValue, refusals);

            return refusals.Count == 0
                ? new(refusals, new(shape, tranches, null, null, null))
                : new(refusals, null);
        }

        refusals.AddRange(TrancheTermsOnAnInstalment(draft));
        var amount = ValidateInstalments(draft, refusals);

        return refusals.Count == 0
            ? new(refusals, new(shape, [], amount.Amount, amount.Cadence, amount.Count))
            : new(refusals, null);
    }

    private static List<ValuationPlanTranche> ValidateTranches(
        ValuationExecutionPlanDraft draft,
        decimal? weightedValue,
        List<ValuationPlanRefusal> refusals)
    {
        var parsed = new List<ValuationPlanTranche>();
        var submitted = draft.Tranches;

        if (submitted is not { Count: > 0 })
        {
            refusals.Add(new("tranches",
                "A tranche ladder must state at least one rung: an allocation percent at a price level, with the discount it was authored as."));
            return parsed;
        }

        refusals.AddRange(InstalmentTermsOnATranche(draft));

        if (weightedValue is null)
        {
            refusals.Add(new("weightedValue",
                "The ladder's prices are discounts off the recorded weighted value, and the assessment holds none: a rung cannot be checked against a value that does not exist."));
            return parsed;
        }

        for (var index = 0; index < submitted.Count; index++)
        {
            var rung = submitted[index];
            var path = $"tranches[{index}]";
            var complete = true;

            if (rung is null)
            {
                refusals.Add(new(path, "A tranche is empty."));
                continue;
            }

            if (rung.AllocationPercent is not { } allocation || allocation <= 0m || allocation > FullAllocationPercent)
            {
                refusals.Add(new($"{path}.allocationPercent",
                    "A rung must state the share of the plan it carries, above 0 and at most 100 percent."));
                complete = false;
            }

            if (rung.Price is not { } price || price <= 0m)
            {
                refusals.Add(new($"{path}.price",
                    "A rung must state a positive absolute price: a level of zero claims a price nobody can buy at."));
                complete = false;
            }

            var discount = rung.DiscountPercent;

            if (discount is not { } stated || stated <= 0m || stated >= FullAllocationPercent)
            {
                refusals.Add(new($"{path}.discountPercent",
                    "A rung must state the discount off the recorded weighted value it was authored as, above 0 and below 100 percent."));
                complete = false;
            }

            if (!complete || rung.AllocationPercent is not { } acceptedAllocation || rung.Price is not { } acceptedPrice ||
                discount is not { } acceptedDiscount)
            {
                continue;
            }

            var expected = Math.Round(
                weightedValue.Value * (1m - (acceptedDiscount / FullAllocationPercent)),
                4,
                MidpointRounding.AwayFromZero);

            if (Math.Abs(acceptedPrice - expected) > PriceTolerance)
            {
                refusals.Add(new($"{path}.price", string.Create(
                    CultureInfo.InvariantCulture,
                    $"The price is {acceptedPrice:0.####} but the recorded weighted value of {weightedValue.Value:0.####} less {acceptedDiscount:0.####}% is {expected:0.####}: the discount and the absolute price must be one fact, not two claims.")));
                continue;
            }

            parsed.Add(new(acceptedAllocation, acceptedPrice, acceptedDiscount));
        }

        if (parsed.Count != submitted.Count)
        {
            return parsed;
        }

        var total = parsed.Sum(rung => rung.AllocationPercent);

        if (Math.Abs(total - FullAllocationPercent) > AllocationTolerance)
        {
            refusals.Add(new("tranches", string.Create(
                CultureInfo.InvariantCulture,
                $"The tranche allocations sum to {total:0.####}% rather than 100%: a plan that deploys only part of the intent is not the plan the analyst stated.")));
            return parsed;
        }

        for (var index = 1; index < parsed.Count; index++)
        {
            if (parsed[index].Price >= parsed[index - 1].Price)
            {
                refusals.Add(new($"tranches[{index}].price", string.Create(
                    CultureInfo.InvariantCulture,
                    $"The rungs must buy at strictly descending prices: rung {index} is {parsed[index].Price:0.####} and rung {index - 1} is {parsed[index - 1].Price:0.####}, so the ladder does not descend.")));
            }
        }

        return parsed;
    }

    private static (decimal? Amount, string? Cadence, int? Count) ValidateInstalments(
        ValuationExecutionPlanDraft draft,
        List<ValuationPlanRefusal> refusals)
    {
        decimal? amount = null;
        string? cadence = null;
        int? count = null;

        if (draft.InstalmentAmount is not { } statedAmount || statedAmount <= 0m)
        {
            refusals.Add(new("instalmentAmount",
                "An instalment plan must state a positive amount for each instalment."));
        }
        else
        {
            amount = statedAmount;
        }

        if (draft.InstalmentCadence is null || draft.InstalmentCadence.Trim().Length == 0)
        {
            refusals.Add(new("instalmentCadence",
                $"An instalment plan must name its cadence: {string.Join(", ", ValuationPlanCadences.All)}."));
        }
        else if (ValuationPlanCadences.Normalize(draft.InstalmentCadence) is not { } normalized)
        {
            refusals.Add(new("instalmentCadence", string.Create(
                CultureInfo.InvariantCulture,
                $"'{draft.InstalmentCadence}' is not a cadence. {string.Join(", ", ValuationPlanCadences.All)}.")));
        }
        else
        {
            cadence = normalized;
        }

        if (draft.InstalmentCount is not { } statedCount || statedCount <= 0)
        {
            refusals.Add(new("instalmentCount",
                "An instalment plan must state a positive number of instalments."));
        }
        else
        {
            count = statedCount;
        }

        return (amount, cadence, count);
    }

    private static IEnumerable<ValuationPlanRefusal> TrancheTermsOnAnInstalment(ValuationExecutionPlanDraft draft) =>
        draft.Tranches is { Count: > 0 }
            ? [new("tranches", "An instalment plan carries no tranche ladder: the shape says which plan this is.")]
            : [];

    private static IEnumerable<ValuationPlanRefusal> InstalmentTermsOnATranche(ValuationExecutionPlanDraft draft)
    {
        if (draft.InstalmentAmount is not null)
        {
            yield return new("instalmentAmount", "A tranche ladder carries no instalment amount: the shape says which plan this is.");
        }

        if (draft.InstalmentCadence is not null)
        {
            yield return new("instalmentCadence", "A tranche ladder carries no instalment cadence: the shape says which plan this is.");
        }

        if (draft.InstalmentCount is not null)
        {
            yield return new("instalmentCount", "A tranche ladder carries no instalment count: the shape says which plan this is.");
        }
    }
}
