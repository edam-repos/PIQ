using PIQ.Domain.Models;

namespace PIQ.Client.Shared;

/// <summary>
/// One recorded assumption as Workbench 1's health meter shows it (<c>WI-0040</c>): the recorded statement, the recorded
/// validation status, the recorded confidence and the tone that confidence falls in.
/// </summary>
/// <remarks>
/// The tone is <see cref="PiqScoreScale"/>'s answer for the recorded confidence and only that, so an assumption nobody
/// evaluated is <see cref="PiqScoreTone.Unknown"/> rather than red (<c>DEC-044</c>, <c>DEC-085</c>). Nothing is scaled,
/// averaged or re-ranked: one recorded row in, one meter out.
/// </remarks>
/// <param name="AssumptionId">Assumption identifier.</param>
/// <param name="Statement">The assumption as a testable statement, as recorded.</param>
/// <param name="Status">Recorded validation status, as recorded.</param>
/// <param name="Confidence">Recorded confidence (0–100); not a measurement when <paramref name="IsAssessed"/> is false.</param>
/// <param name="Tone">The tone the recorded confidence falls in, or Unknown when it was never evaluated.</param>
/// <param name="IsAssessed">Whether the platform recorded an evaluation date for the assumption.</param>
/// <param name="LastEvaluatedDate">When evidence last evaluated it, absent when it never was.</param>
public sealed record PiqAssumptionMeter(
    Guid AssumptionId,
    string Statement,
    string Status,
    decimal Confidence,
    PiqScoreTone Tone,
    bool IsAssessed,
    DateTime? LastEvaluatedDate);

/// <summary>One recorded validation status and how many recorded assumptions carry it.</summary>
/// <param name="Status">Status exactly as the platform recorded it.</param>
/// <param name="Count">How many recorded assumptions carry it.</param>
public sealed record PiqAssumptionStatusCount(string Status, int Count);

/// <summary>
/// Workbench 1's assumption board (<c>WI-0040</c>): the recorded assumptions as meters, the recorded status counts beside
/// them, and how many of them nobody ever evaluated.
/// </summary>
/// <remarks>
/// Counting recorded rows is a projection, not an analysis: the counts are tallies of the rows the API returned, they are
/// not scores. The board carries the platform's own vocabulary order
/// (<see cref="AssumptionValidationStatus.All"/>) so two reads of the same thesis print their groups the same way, and a
/// status outside the vocabulary keeps its recorded text and sorts after the known ones. An empty board is an empty board —
/// the page turns it into a named absence (<c>DEC-044</c>).
/// </remarks>
/// <param name="Meters">One meter per recorded assumption, in the order the route returned them.</param>
/// <param name="Groups">The recorded statuses that occur, in vocabulary order, with their counts.</param>
/// <param name="UnassessedCount">How many recorded assumptions carry no evaluation date.</param>
public sealed record PiqAssumptionBoard(
    IReadOnlyList<PiqAssumptionMeter> Meters,
    IReadOnlyList<PiqAssumptionStatusCount> Groups,
    int UnassessedCount)
{
    /// <summary>Whether the thesis recorded no assumption at all.</summary>
    public bool IsEmpty => Meters.Count == 0;

    /// <summary>Builds the board from the recorded thesis, or from nothing when no thesis was read.</summary>
    /// <param name="thesis">The recorded thesis, or <c>null</c> when the read found none.</param>
    /// <returns>The board; empty when there is no recorded thesis or no recorded assumption.</returns>
    public static PiqAssumptionBoard From(RecordedThesis? thesis)
    {
        if (thesis is null || thesis.Assumptions.Count == 0)
        {
            return new PiqAssumptionBoard([], [], 0);
        }

        var meters = new List<PiqAssumptionMeter>(thesis.Assumptions.Count);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var assumption in thesis.Assumptions)
        {
            var isAssessed = assumption.LastEvaluatedDate is not null;

            meters.Add(new PiqAssumptionMeter(
                assumption.AssumptionId,
                assumption.Statement,
                assumption.ValidationStatus,
                assumption.ConfidenceScore,
                isAssessed ? PiqScoreScale.ToneFor(assumption.ConfidenceScore) : PiqScoreTone.Unknown,
                isAssessed,
                assumption.LastEvaluatedDate));

            var status = string.IsNullOrWhiteSpace(assumption.ValidationStatus)
                ? AssumptionValidationStatus.Unverified
                : assumption.ValidationStatus;

            counts[status] = counts.TryGetValue(status, out var count) ? count + 1 : 1;
        }

        // Vocabulary order first, then any status the platform does not name, so the board cannot reorder itself between
        // two reads of the same record.
        var groups = new List<PiqAssumptionStatusCount>(counts.Count);

        foreach (var status in AssumptionValidationStatus.All)
        {
            if (counts.Remove(status, out var count))
            {
                groups.Add(new PiqAssumptionStatusCount(status, count));
            }
        }

        foreach (var status in counts.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            groups.Add(new PiqAssumptionStatusCount(status.Key, status.Value));
        }

        return new PiqAssumptionBoard(
            meters,
            groups,
            meters.Count(meter => !meter.IsAssessed));
    }
}

/// <summary>
/// The recorded expectation scenario as Workbench 1 draws it (<c>WI-0040</c>, <c>DEC-092</c>): the platform's anchor,
/// dispersion and three bands, with the counts and the evidence fingerprint they were recorded from.
/// </summary>
/// <remarks>
/// This type can only exist for an assessment the platform recorded as assessable and that carries all three bands, which
/// is why it has no "not assessable" member: a scenario the platform could not support is an absence, and the page prints
/// the platform's own rationale instead of a zero band (<c>DEC-042</c>, <c>DEC-044</c>). Every number here is the recorded
/// one; the client interpolates nothing (<c>DEC-035</c>).
/// </remarks>
/// <param name="ExpectationType">The analysed measure, as recorded.</param>
/// <param name="CalculatedAt">Instant the assessment was recorded (UTC).</param>
/// <param name="Anchor">Recorded mean expectation.</param>
/// <param name="Dispersion">Recorded floored standard deviation.</param>
/// <param name="Bear">Recorded lower scenario.</param>
/// <param name="Base">Recorded central scenario.</param>
/// <param name="Bull">Recorded upper scenario.</param>
/// <param name="RealisedVariancePercent">Recorded realised variance, absent when nothing has resolved.</param>
/// <param name="ResolvedSharePercent">Recorded share of expectations whose outcome resolved.</param>
/// <param name="ExpectationCount">Expectations recorded for the measure.</param>
/// <param name="ResolvedCount">Of those, how many have a recorded outcome.</param>
/// <param name="Rationale">The platform's explanation, recorded alongside the numbers.</param>
/// <param name="EvidenceFingerprint">Digest of exactly the facts the numbers came from.</param>
public sealed record PiqRecordedScenario(
    string ExpectationType,
    DateTime CalculatedAt,
    decimal Anchor,
    decimal Dispersion,
    decimal Bear,
    decimal Base,
    decimal Bull,
    decimal? RealisedVariancePercent,
    decimal ResolvedSharePercent,
    int ExpectationCount,
    int ResolvedCount,
    string Rationale,
    string EvidenceFingerprint);

/// <summary>Projects a recorded expectation assessment into the scenario panel, or into the absence it really is.</summary>
public static class PiqExpectationPanel
{
    /// <summary>
    /// Projects the recorded assessment into the three recorded bands.
    /// </summary>
    /// <param name="assessment">The recorded assessment, when the read carried one.</param>
    /// <returns>
    /// The recorded scenario, or <c>null</c> when no assessment was recorded, when the platform recorded it as not
    /// assessable, or when any of the three bands is absent. <c>null</c> means "the platform recorded no band", never
    /// "a band of zero" (<c>DEC-042</c>, <c>DEC-044</c>).
    /// </returns>
    public static PiqRecordedScenario? From(RecordedExpectationAssessment? assessment)
    {
        if (assessment is null
            || !assessment.IsAssessable
            || assessment.Bear is not { } bear
            || assessment.Base is not { } baseValue
            || assessment.Bull is not { } bull)
        {
            return null;
        }

        return new PiqRecordedScenario(
            assessment.ExpectationType,
            assessment.CalculatedAt,
            assessment.Anchor,
            assessment.Dispersion,
            bear,
            baseValue,
            bull,
            assessment.RealisedVariancePercent,
            assessment.ResolvedSharePercent,
            assessment.ExpectationCount,
            assessment.ResolvedCount,
            assessment.Rationale,
            assessment.EvidenceFingerprint);
    }
}

/// <summary>One recorded option contract as Workbench 3's chain table prints it (<c>WI-0044</c>).</summary>
/// <param name="ContractId">Recorded contract identifier.</param>
/// <param name="OptionType">Recorded option type ("Call" or "Put"), as stored.</param>
/// <param name="Strike">Recorded strike price.</param>
/// <param name="ExpirationDate">Recorded expiration.</param>
/// <param name="ImpliedVolatility">Recorded implied volatility.</param>
/// <param name="Delta">Recorded delta.</param>
/// <param name="Gamma">Recorded gamma.</param>
/// <param name="Theta">Recorded theta.</param>
/// <param name="Vega">Recorded vega.</param>
/// <param name="Rho">Recorded rho.</param>
/// <param name="Volume">Recorded contracts traded in the session.</param>
/// <param name="OpenInterest">Recorded open interest.</param>
/// <param name="LastPrice">Recorded last traded premium.</param>
public sealed record PiqOptionChainRow(
    string ContractId,
    string OptionType,
    decimal Strike,
    DateTime ExpirationDate,
    decimal ImpliedVolatility,
    decimal Delta,
    decimal Gamma,
    decimal Theta,
    decimal Vega,
    decimal Rho,
    long Volume,
    long OpenInterest,
    decimal LastPrice);

/// <summary>
/// Workbench 3's recorded chain (<c>WI-0044</c>): the contracts in the order the route returned them — expiration, then
/// strike, then option type — with the counts a reader needs to see how much of a chain exists.
/// </summary>
/// <remarks>
/// The rows are passed through and not re-sorted, because the order is the platform's and sorting it again in the browser
/// would only invite the browser to disagree. The counts are tallies of recorded rows. An empty table carries the
/// platform's own note (<c>DEC-044</c>) rather than a fabricated row, and an option type outside "Call"/"Put" is still
/// printed in its recorded row but counted in neither column, so the counts can be checked against the rows.
/// </remarks>
/// <param name="Rows">The recorded contracts, in the route's order.</param>
/// <param name="CallCount">How many recorded rows are calls.</param>
/// <param name="PutCount">How many recorded rows are puts.</param>
/// <param name="ExpirationCount">How many distinct recorded expirations the rows cover.</param>
/// <param name="StrikeCount">How many distinct recorded strikes the rows cover.</param>
/// <param name="Note">The platform's reason the chain is empty, or <c>null</c> when rows were returned.</param>
public sealed record PiqOptionChainTable(
    IReadOnlyList<PiqOptionChainRow> Rows,
    int CallCount,
    int PutCount,
    int ExpirationCount,
    int StrikeCount,
    string? Note)
{
    /// <summary>Whether the chain recorded no contract at all.</summary>
    public bool IsEmpty => Rows.Count == 0;

    /// <summary>Builds the table from the recorded chain, or from nothing when the read found none.</summary>
    /// <param name="chain">The recorded chain, or <c>null</c> when the read failed.</param>
    /// <returns>The table; empty when the chain holds no contract.</returns>
    public static PiqOptionChainTable From(OpportunityOptionChain? chain)
    {
        if (chain is null || chain.Contracts.Count == 0)
        {
            return new PiqOptionChainTable([], 0, 0, 0, 0, chain?.Note);
        }

        var rows = new List<PiqOptionChainRow>(chain.Contracts.Count);

        foreach (var contract in chain.Contracts)
        {
            rows.Add(new PiqOptionChainRow(
                contract.ContractId,
                contract.OptionType,
                contract.Strike,
                contract.ExpirationDate,
                contract.ImpliedVolatility,
                contract.Delta,
                contract.Gamma,
                contract.Theta,
                contract.Vega,
                contract.Rho,
                contract.Volume,
                contract.OpenInterest,
                contract.LastPrice));
        }

        return new PiqOptionChainTable(
            rows,
            rows.Count(row => string.Equals(row.OptionType, "Call", StringComparison.OrdinalIgnoreCase)),
            rows.Count(row => string.Equals(row.OptionType, "Put", StringComparison.OrdinalIgnoreCase)),
            rows.Select(row => row.ExpirationDate.Date).Distinct().Count(),
            rows.Select(row => row.Strike).Distinct().Count(),
            chain.Note);
    }
}

/// <summary>
/// Workbench 3's inventory of the three recorded risk domains (<c>WI-0044</c>): the thesis's own risk factors, the option
/// chain's recorded Greeks, and the recorded expectation scenario.
/// </summary>
/// <remarks>
/// This is a count of what the platform recorded, not a risk score: <see cref="DomainsWithRecordedRows"/> is 0–3 and says
/// only how many of the three sources answered with at least one recorded row. It exists so the page can tell "this
/// opportunity records no market risk at all" apart from "the chain read failed" without inventing either
/// (<c>DEC-044</c>).
/// </remarks>
/// <param name="ThesisRisks">The recorded thesis risk factors.</param>
/// <param name="Chain">The recorded option chain.</param>
/// <param name="Scenario">The recorded expectation scenario, or <c>null</c> when the platform recorded no band.</param>
public sealed record PiqRiskInventory(
    IReadOnlyList<RecordedRisk> ThesisRisks,
    PiqOptionChainTable Chain,
    PiqRecordedScenario? Scenario)
{
    /// <summary>How many of the three recorded domains answered with at least one recorded row.</summary>
    public int DomainsWithRecordedRows =>
        (ThesisRisks.Count > 0 ? 1 : 0) + (Chain.IsEmpty ? 0 : 1) + (Scenario is null ? 0 : 1);

    /// <summary>Whether none of the three domains recorded anything.</summary>
    public bool IsEmpty => DomainsWithRecordedRows == 0;

    /// <summary>Builds the inventory from the three reads, tolerating any of them being absent.</summary>
    /// <param name="thesis">The recorded thesis, when it could be read.</param>
    /// <param name="chain">The recorded chain, when it could be read.</param>
    /// <param name="assessment">The recorded expectation assessment, when it could be read.</param>
    /// <returns>The inventory; every member is empty when nothing was recorded.</returns>
    public static PiqRiskInventory From(
        RecordedThesis? thesis,
        OpportunityOptionChain? chain,
        RecordedExpectationAssessment? assessment) =>
        new(
            thesis?.Risks ?? [],
            PiqOptionChainTable.From(chain),
            PiqExpectationPanel.From(assessment));
}
