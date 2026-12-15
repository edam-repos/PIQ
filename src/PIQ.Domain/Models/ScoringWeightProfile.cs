namespace PIQ.Domain.Models;

/// <summary>
/// One applied MOIF weight contract (<c>WAVE-6.3</c>, <c>WI-0323</c>): the durable record of which weights the platform scores
/// opportunities under, when they were applied, by whom and from what source.
/// </summary>
/// <remarks>
/// <para>
/// <b>Applied, not proposed.</b> A calibration proposal names a version it would create and is recorded, not applied
/// (<c>DEC-115</c>). This row is the other half: the reviewed decision that a set is now the contract. The newest applied row is the
/// active set; older rows stay, so reverting is naming an earlier version again rather than remembering what it was.
/// </para>
/// <para>
/// <b>The weights are stored, not recomputed.</b> A score names the version it used, and this row is what that version means — a
/// year later the same numbers are still here.
/// </para>
/// </remarks>
public sealed class ScoringWeightProfile
{
    /// <summary>Identity of the applied set.</summary>
    public Guid ProfileId { get; set; }

    /// <summary>Version identifier, such as <c>MOIF-W2</c>; unique across the platform.</summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>How the set describes itself.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Weight of the market-structure dimension.</summary>
    public decimal MarketStructureWeight { get; set; }

    /// <summary>Weight of the security-strength dimension.</summary>
    public decimal SecurityStrengthWeight { get; set; }

    /// <summary>Weight of the technical-confirmation dimension.</summary>
    public decimal TechnicalConfirmationWeight { get; set; }

    /// <summary>Weight of the contract-quality dimension.</summary>
    public decimal ContractQualityWeight { get; set; }

    /// <summary>Weight of the risk/reward dimension.</summary>
    public decimal RiskRewardWeight { get; set; }

    /// <summary>Weight of the historical-analogue dimension.</summary>
    public decimal HistoricalAnalogueWeight { get; set; }

    /// <summary>Weight of the thesis-integrity dimension.</summary>
    public decimal ThesisIntegrityWeight { get; set; }

    /// <summary>What applied it: a calibration proposal fingerprint, or <c>manual</c> with the reason.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Principal that applied it.</summary>
    public string AppliedBy { get; set; } = string.Empty;

    /// <summary>When it was applied.</summary>
    public DateTimeOffset AppliedAtUtc { get; set; }

    /// <summary>Why the change was made, in the operator's words.</summary>
    public string Note { get; set; } = string.Empty;
}
