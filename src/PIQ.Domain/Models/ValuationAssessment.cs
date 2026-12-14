namespace PIQ.Domain.Models;

/// <summary>
/// One recorded spectrum (<c>WAVE-4.5</c>, <c>WI-0249</c>, <c>DEC-184</c>): the arithmetic PIQ 09 §4 asks for, stored against
/// the exact assumption-set version it read so the number can be reproduced from its own inputs rather than remembered.
/// </summary>
/// <remarks>
/// <para>
/// <b>A value that cannot be reproduced is an opinion.</b> The row names the set by identifier <b>and</b> version, keeps every
/// scenario composite, the weighted value, the dispersion, the range and the base-case disagreement, and stores the per-method
/// detail (the values, the weights and the absence reasons) as one document. Anything the read needs to say how the number was
/// made is on the row; nothing is re-derived when it is read back.
/// </para>
/// <para>
/// <b>Immutable once written.</b> There is no update and no delete: a re-run writes another row naming the set version it used,
/// and the earlier row stays readable for ever — the <c>ValuationAssumptionSet</c> posture (<c>DEC-179</c>), applied to the
/// value those assumptions produced.
/// </para>
/// <para>
/// <b>It moves no score and creates no expectation.</b> This row is arithmetic over authored inputs; it writes no MOIF score,
/// no expectation, no thesis state and no recommendation (<c>DEC-111</c>, <c>DEC-173</c>).
/// </para>
/// </remarks>
public class ValuationAssessment
{
    /// <summary>Assessment identity.</summary>
    public Guid AssessmentId { get; set; }

    /// <summary>The opportunity the assessment describes.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary>The assumption set the arithmetic read.</summary>
    public Guid AssumptionSetId { get; set; }

    /// <summary>The version of that set, recorded so a value can never be attributed to the wrong inputs.</summary>
    public int AssumptionSetVersion { get; set; }

    /// <summary>Digest of that version's authored content, as the set recorded it.</summary>
    public string AssumptionSetFingerprint { get; set; } = string.Empty;

    /// <summary>Whether the spectrum produced a probability-weighted value.</summary>
    public bool IsAssessable { get; set; }

    /// <summary>The bear case's weighted composite, or <c>null</c> when no weighted method had a value there.</summary>
    public decimal? BearComposite { get; set; }

    /// <summary>The base case's weighted composite, or <c>null</c>.</summary>
    public decimal? BaseComposite { get; set; }

    /// <summary>The bull case's weighted composite, or <c>null</c>.</summary>
    public decimal? BullComposite { get; set; }

    /// <summary>The probability-weighted value over the scenarios that produced a composite, or <c>null</c>.</summary>
    public decimal? WeightedValue { get; set; }

    /// <summary>How many scenarios the weighted value used.</summary>
    public int ScenarioCount { get; set; }

    /// <summary>The authored probability the weighted value used.</summary>
    public decimal? ProbabilityMass { get; set; }

    /// <summary>The weighted standard deviation of the composites about the weighted value, or <c>null</c>.</summary>
    public decimal? Dispersion { get; set; }

    /// <summary>The lowest scenario composite, or <c>null</c>.</summary>
    public decimal? RangeLow { get; set; }

    /// <summary>The highest scenario composite, or <c>null</c>.</summary>
    public decimal? RangeHigh { get; set; }

    /// <summary>The spread between the methods used in the base case, or <c>null</c>.</summary>
    public decimal? Disagreement { get; set; }

    /// <summary>That spread as a percentage of the base composite, or <c>null</c>.</summary>
    public decimal? DisagreementPercent { get; set; }

    /// <summary>How many methods the disagreement was measured over.</summary>
    public int BaseMethodCount { get; set; }

    /// <summary>The liquidation floor per share, served beside the spectrum and never weighted, or <c>null</c>.</summary>
    public decimal? FloorPerShare { get; set; }

    /// <summary>
    /// The last recorded close at the instant the assessment was computed, or <c>null</c> on a row recorded before
    /// <c>WAVE-4.8</c> and when no bar was recorded (<c>WI-0254</c>). It stays <b>outside</b> the evidence fingerprint
    /// (<c>DEC-184</c> point 8): it entered no method's arithmetic, and recording it is what lets a later comparison say that a
    /// price move changed nothing.
    /// </summary>
    public decimal? LastClose { get; set; }

    /// <summary>The session that close belongs to, or <c>null</c>.</summary>
    public DateTime? LastSession { get; set; }

    /// <summary>
    /// Every scenario's method readings as a JSON document: the method, its label, its authored weight, its per-share value and
    /// the reason when there is none. Stored rather than re-derived, so the read serves what was computed.
    /// </summary>
    public string SpectrumJson { get; set; } = "[]";

    /// <summary>Digest of exactly the inputs the arithmetic read; never of the clock (<c>DEC-039</c>).</summary>
    public string EvidenceFingerprint { get; set; } = string.Empty;

    /// <summary>Why this assessment was recorded, in the author's words.</summary>
    public string Rationale { get; set; } = string.Empty;

    /// <summary>Principal that ran it.</summary>
    public string Author { get; set; } = string.Empty;

    /// <summary>Instant the assessment was recorded (UTC).</summary>
    public DateTimeOffset CalculatedAt { get; set; }
}
