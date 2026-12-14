namespace PIQ.Domain.Models;

/// <summary>
/// One recorded staged plan (<c>WAVE-4.6</c>, <c>WI-0251</c>, <c>DEC-185</c>): a tranche ladder or an instalment schedule the
/// analyst authored, naming the recorded assessment it was built from and stating in its own row that it is not an order.
/// </summary>
/// <remarks>
/// <para>
/// <b>An intention, not a measurement.</b> Every other row this stage records is arithmetic over recorded facts; this one is
/// different in kind: it holds what somebody <em>means to do</em>, with an author, an instant and a reason. It is still
/// immutable, and a re-thought plan is a new row rather than an edit, for the same reason a recorded value is: a plan that can
/// be rewritten under the reader is not a record.
/// </para>
/// <para>
/// <b>Two shapes, one table.</b> <see cref="Shape"/> is <c>Tranches</c> or <c>Instalments</c>. A ladder stores its rungs as one
/// document (each rung's allocation percent, absolute price and authored discount); an instalment plan stores its amount,
/// cadence and count as columns. One table because the attribution, the validation and the not-an-order statement are the same
/// for both shapes, and a reader compares them on the same record.
/// </para>
/// <para>
/// <b>It names what it was built from.</b> The assessment id, the assumption-set id and version, the weighted value it
/// discounted, the margin and the last close <em>and its session</em> are all on the row: a plan whose inputs have moved is
/// visible without re-deriving anything, and a later session cannot silently re-price a recorded plan.
/// </para>
/// <para>
/// <b>Not an order.</b> There is no broker client, no route that places an order, no fill and no position, and
/// <see cref="NotAnOrderStatement"/> says so <em>as a stored field</em> rather than as prose around the table (<c>D9</c>,
/// <c>DEC-103</c>, <c>DEC-105</c>).
/// </para>
/// </remarks>
public class ValuationExecutionPlan
{
    /// <summary>Plan identity.</summary>
    public Guid PlanId { get; set; }

    /// <summary>The opportunity the plan belongs to.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary>The recorded assessment the plan was built from, named rather than joined.</summary>
    public Guid AssessmentId { get; set; }

    /// <summary>The assumption set the assessment named, recorded so the plan's inputs are attributable.</summary>
    public Guid AssumptionSetId { get; set; }

    /// <summary>The version of that set.</summary>
    public int AssumptionSetVersion { get; set; }

    /// <summary>The recorded probability-weighted value the ladder's discounts were taken from, or <c>null</c>.</summary>
    public decimal? WeightedValue { get; set; }

    /// <summary>The margin the assessment's own set authored, recorded beside the value.</summary>
    public decimal? MarginOfSafety { get; set; }

    /// <summary>The last recorded close at the instant the plan was recorded, or <c>null</c> when no bar was recorded.</summary>
    public decimal? LastClose { get; set; }

    /// <summary>The session that close belongs to, or <c>null</c>.</summary>
    public DateTime? LastSession { get; set; }

    /// <summary><c>Tranches</c> or <c>Instalments</c>, from <see cref="Analytics.ValuationPlanShapes"/>.</summary>
    public string Shape { get; set; } = string.Empty;

    /// <summary>
    /// The ladder as one document: each rung's allocation percent, absolute price and authored discount. Empty for an
    /// instalment plan.
    /// </summary>
    public string TranchesJson { get; set; } = "[]";

    /// <summary>The amount each instalment is, or <c>null</c> for a tranche ladder.</summary>
    public decimal? InstalmentAmount { get; set; }

    /// <summary>The cadence an instalment plan runs at, or <c>null</c> for a tranche ladder.</summary>
    public string? InstalmentCadence { get; set; }

    /// <summary>How many instalments an instalment plan holds, or <c>null</c> for a tranche ladder.</summary>
    public int? InstalmentCount { get; set; }

    /// <summary>
    /// The statement that this plan is not an order, stored on the row rather than only in the prose that describes it
    /// (<c>DEC-185</c> point 8).
    /// </summary>
    public string NotAnOrderStatement { get; set; } = string.Empty;

    /// <summary>Why the plan exists, in the author's words.</summary>
    public string Rationale { get; set; } = string.Empty;

    /// <summary>Principal that recorded it.</summary>
    public string Author { get; set; } = string.Empty;

    /// <summary>Instant the plan was recorded (UTC).</summary>
    public DateTimeOffset RecordedAt { get; set; }
}
