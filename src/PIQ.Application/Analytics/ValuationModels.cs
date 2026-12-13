using PIQ.Domain.Analytics;

namespace PIQ.Application.Analytics;

/// <summary>
/// One input a valuation method reads (<c>WAVE-4.1</c>): the fact's name, what kind of fact it is, its value or the reason
/// it is absent, and the instant it describes.
/// </summary>
/// <param name="Name">The input's name, as the specification calls it.</param>
/// <param name="Kind">Where the fact comes from: <c>statement</c>, <c>bar</c>, <c>derived</c> or <c>authored</c>.</param>
/// <param name="Value">The recorded or derived value, or <c>null</c> when the record does not carry it.</param>
/// <param name="AsOf">The period end or session the value describes, when it has one.</param>
/// <param name="Status"><c>recorded</c>, <c>derived</c> or <c>absent</c>.</param>
/// <param name="Absence">Why the input is absent, or <c>null</c> when it is present.</param>
/// <param name="Basis">How a derived input was produced, or <c>null</c> for a recorded one.</param>
public sealed record ValuationInputModel(
    string Name,
    string Kind,
    decimal? Value,
    DateTime? AsOf,
    string Status,
    string? Absence,
    string? Basis = null);

/// <summary>
/// Whether one method can be evaluated, with the platform's reason (<c>WAVE-4.1</c>). A method is never reported as
/// "partially" assessable.
/// </summary>
/// <param name="Method">Method identifier.</param>
/// <param name="IsAssessable">Whether every fact the method needs is recorded.</param>
/// <param name="Reason">What the method would read, or what the record lacks.</param>
public sealed record ValuationMethodModel(string Method, bool IsAssessable, string Reason);

/// <summary>
/// The coverage read of one opportunity (<c>WAVE-4.1</c>, PIQ 09 §5.1–5.2): what the record holds for every input the
/// methods read, and which methods it supports today.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Sector">Recorded sector — the peer cohort's basis.</param>
/// <param name="Basis">How the trailing-twelve-month figure was produced, or why it was not.</param>
/// <param name="Absence">The reason no trailing-twelve-month figure exists, or <c>null</c> when one does.</param>
/// <param name="PeriodsRead">Statement periods read.</param>
/// <param name="QuarterlyPeriods">How many of them are quarterly.</param>
/// <param name="LastPeriodEnd">End of the most recent recorded period.</param>
/// <param name="LastSession">Most recent recorded session.</param>
/// <param name="Inputs">Every input, with its provenance or its absence.</param>
/// <param name="Methods">One coverage row per method.</param>
/// <param name="Note">What this read is, and what it is not.</param>
public sealed record ValuationInputsModel(
    Guid OpportunityId,
    string Symbol,
    string Sector,
    string Basis,
    string? Absence,
    int PeriodsRead,
    int QuarterlyPeriods,
    DateTime? LastPeriodEnd,
    DateTime? LastSession,
    IReadOnlyList<ValuationInputModel> Inputs,
    IReadOnlyList<ValuationMethodModel> Methods,
    string Note);

/// <summary>
/// The peer cohort and the medians it supports (<c>WAVE-4.1</c>, PIQ 09 §3.2).
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the subject is filed under.</param>
/// <param name="Sector">Recorded sector the cohort was taken over.</param>
/// <param name="Basis">How the cohort was selected, including who was left out and why.</param>
/// <param name="Rows">One row per peer, including the peers that could not be measured.</param>
/// <param name="Pe">The P/E median over the cohort.</param>
/// <param name="Ps">The P/S median over the cohort.</param>
/// <param name="Note">What a peer median is and is not.</param>
public sealed record ValuationCohortModel(
    Guid OpportunityId,
    string Symbol,
    string Sector,
    string Basis,
    IReadOnlyList<PeerMultipleRow> Rows,
    PeerMultipleMedian Pe,
    PeerMultipleMedian Ps,
    string Note);
