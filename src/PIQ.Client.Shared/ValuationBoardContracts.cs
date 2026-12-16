namespace PIQ.Client.Shared;

/// <summary>
/// One cell of the valuation board as the client binds it (<c>WAVE-4.11</c>, <c>WI-0262</c>): a number, or the named absence that
/// stands in its place. The client renders whichever it receives and derives neither.
/// </summary>
/// <param name="Value">The served value, or <c>null</c>.</param>
/// <param name="Absence">Why there is no value, or <c>null</c>.</param>
public sealed record BoardCell(decimal? Value, string? Absence)
{
    /// <summary>Whether the cell carries a number.</summary>
    public bool IsPresent => Value is not null;
}

/// <summary>One recorded tranche tier as the board shows it (<c>WAVE-4.11</c>).</summary>
/// <param name="DiscountPercent">The authored discount off the weighted value.</param>
/// <param name="Price">The absolute price level, or the absence.</param>
/// <param name="AllocationPercent">The share of the plan this tier carries.</param>
public sealed record ValuationBoardTier(decimal DiscountPercent, BoardCell Price, BoardCell AllocationPercent);

/// <summary>The technical context beside a row (<c>WAVE-4.11</c>, <c>D11</c>): context, never a signal.</summary>
/// <param name="DistanceFromMa50">The close's distance from the 50-session mean, as a percentage, or the absence.</param>
/// <param name="DistanceFromMa200">The close's distance from the 200-session mean, as a percentage, or the absence.</param>
/// <param name="Rsi14">The 14-session index, or the absence.</param>
/// <param name="PatternState">The cup-and-handle state, or <c>null</c>.</param>
public sealed record ValuationBoardTechnical(
    BoardCell DistanceFromMa50,
    BoardCell DistanceFromMa200,
    BoardCell Rsi14,
    string? PatternState);

/// <summary>One row of the board as the client binds it (<c>WAVE-4.11</c>).</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker.</param>
/// <param name="CompanyName">Company name.</param>
/// <param name="ReferenceClose">The last recorded close.</param>
/// <param name="OwnMultiple">The company's own price/earnings multiple.</param>
/// <param name="PeerMedian">The peer cohort's median multiple.</param>
/// <param name="PeerMedianCount">How many peers the median used.</param>
/// <param name="PeerValue">The peer-multiples value per share.</param>
/// <param name="DiscountedCashFlowValue">The discounted cash flow per share.</param>
/// <param name="DividendDiscountValue">The dividend discount per share.</param>
/// <param name="AssetFloor">The liquidation floor per share.</param>
/// <param name="BearComposite">The bear composite.</param>
/// <param name="BaseComposite">The base composite.</param>
/// <param name="BullComposite">The bull composite.</param>
/// <param name="WeightedValue">The probability-weighted value.</param>
/// <param name="MarginOfSafety">The authored margin.</param>
/// <param name="MaximumEntry">`weighted × (1 − margin)`.</param>
/// <param name="RequiredPriceChange">`maximum ÷ close − 1`, as a percentage.</param>
/// <param name="Technical">The technical context.</param>
/// <param name="Tiers">The recorded tiers.</param>
/// <param name="Absence">Why the valuation block is absent, or <c>null</c>.</param>
/// <param name="Review">The platform's review sentence when the set is malformed, or <c>null</c>.</param>
/// <param name="IsPlatformDefault">Whether the row rests on a provisional default recorded by the pass (<c>DEC-198</c>).</param>
public sealed record ValuationBoardRow(
    Guid OpportunityId,
    string Symbol,
    string CompanyName,
    BoardCell ReferenceClose,
    BoardCell OwnMultiple,
    BoardCell PeerMedian,
    int? PeerMedianCount,
    BoardCell PeerValue,
    BoardCell DiscountedCashFlowValue,
    BoardCell DividendDiscountValue,
    BoardCell AssetFloor,
    BoardCell BearComposite,
    BoardCell BaseComposite,
    BoardCell BullComposite,
    BoardCell WeightedValue,
    BoardCell MarginOfSafety,
    BoardCell MaximumEntry,
    BoardCell RequiredPriceChange,
    ValuationBoardTechnical Technical,
    IReadOnlyList<ValuationBoardTier> Tiers,
    string? Absence,
    string? Review,
    bool IsPlatformDefault);

/// <summary>The board read as the client binds it (<c>WAVE-4.11</c>): one row per tracked ticker.</summary>
/// <param name="Rows">The rows.</param>
/// <param name="Basis">What the board read, and what it did not.</param>
/// <param name="Note">What the board is, and what it is not.</param>
/// <param name="ReadAt">When the read happened.</param>
public sealed record ValuationBoardRead(
    IReadOnlyList<ValuationBoardRow> Rows,
    string Basis,
    string Note,
    DateTimeOffset ReadAt);
