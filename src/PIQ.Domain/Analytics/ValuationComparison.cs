using System.Globalization;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One recorded method reading as a comparison sees it (<c>WAVE-4.8</c>, <c>WI-0254</c>): the scenario it belongs to, the
/// method, its label, the per-share value it produced and the weight it carried.
/// </summary>
/// <param name="Scenario">Which scenario the reading belongs to.</param>
/// <param name="Method">Method identifier.</param>
/// <param name="Label">What the value measured, in the method's own words.</param>
/// <param name="PerShareValue">The per-share value, or <c>null</c> when the method had none.</param>
/// <param name="Weight">The authored weight.</param>
public sealed record ValuationMethodReadingSnapshot(
    string Scenario,
    string Method,
    string Label,
    decimal? PerShareValue,
    decimal Weight);

/// <summary>
/// One recorded assessment as a comparison sees it (<c>WAVE-4.8</c>, <c>WI-0254</c>): the numbers on the row, the close it saw
/// and every method reading it stored.
/// </summary>
/// <param name="AssessmentId">The row's identity.</param>
/// <param name="CalculatedAt">Instant it was recorded.</param>
/// <param name="AssumptionSetVersion">The set version it named.</param>
/// <param name="EvidenceFingerprint">Digest of the inputs it read — the aggregates and the cohort, never the close.</param>
/// <param name="WeightedValue">The recorded weighted value, or <c>null</c>.</param>
/// <param name="BaseComposite">The base composite, or <c>null</c>.</param>
/// <param name="BearComposite">The bear composite, or <c>null</c>.</param>
/// <param name="BullComposite">The bull composite, or <c>null</c>.</param>
/// <param name="LastClose">The close the row recorded, or <c>null</c> on a row written before the close was stored.</param>
/// <param name="LastSession">The session that close belongs to, or <c>null</c>.</param>
/// <param name="Methods">Every recorded method reading, one row per scenario and method.</param>
public sealed record ValuationAssessmentSnapshot(
    Guid AssessmentId,
    DateTimeOffset CalculatedAt,
    int AssumptionSetVersion,
    string EvidenceFingerprint,
    decimal? WeightedValue,
    decimal? BaseComposite,
    decimal? BearComposite,
    decimal? BullComposite,
    decimal? LastClose,
    DateTime? LastSession,
    IReadOnlyList<ValuationMethodReadingSnapshot> Methods);

/// <summary>One authored scenario as a comparison sees it (<c>WAVE-4.8</c>, <c>WI-0254</c>).</summary>
/// <param name="Kind">Which case it is.</param>
/// <param name="Probability">The authored probability.</param>
/// <param name="GrowthRate">The growth rate the discounted cash flow projects.</param>
/// <param name="DiscountRate">The discount rate.</param>
/// <param name="PeerMultiple">The peer multiple.</param>
/// <param name="DividendGrowthRate">The dividend growth rate.</param>
public sealed record ValuationSetScenarioSnapshot(
    string Kind,
    decimal Probability,
    decimal GrowthRate,
    decimal DiscountRate,
    decimal PeerMultiple,
    decimal DividendGrowthRate);

/// <summary>
/// One authored set version as a comparison sees it (<c>WAVE-4.8</c>, <c>WI-0254</c>): the parameters a change is listed
/// against, and the fingerprint that says two versions carry the same numbers.
/// </summary>
/// <param name="Version">The version ordinal.</param>
/// <param name="Fingerprint">Digest of the content.</param>
/// <param name="HorizonYears">Projection horizon.</param>
/// <param name="TerminalGrowthRate">Terminal growth rate.</param>
/// <param name="MarginOfSafety">Margin of safety.</param>
/// <param name="PreferredEquity">Preferred equity.</param>
/// <param name="Intangibles">Intangibles.</param>
/// <param name="PeerWeight">Weight of the peer-multiples method.</param>
/// <param name="CashFlowWeight">Weight of the discounted-cash-flow method.</param>
/// <param name="DividendWeight">Weight of the dividend-discount method.</param>
/// <param name="Scenarios">One row per authored scenario.</param>
public sealed record ValuationSetSnapshot(
    int Version,
    string Fingerprint,
    int HorizonYears,
    decimal TerminalGrowthRate,
    decimal MarginOfSafety,
    decimal PreferredEquity,
    decimal Intangibles,
    decimal PeerWeight,
    decimal CashFlowWeight,
    decimal DividendWeight,
    IReadOnlyList<ValuationSetScenarioSnapshot> Scenarios);

/// <summary>
/// One method's value on both sides of the comparison (<c>WAVE-4.8</c>, <c>WI-0254</c>), with the delta when both sides have
/// a number.
/// </summary>
/// <param name="Scenario">Which scenario the reading belongs to.</param>
/// <param name="Method">Method identifier.</param>
/// <param name="Label">What the value measured.</param>
/// <param name="From">The earlier value, or <c>null</c>.</param>
/// <param name="To">The later value, or <c>null</c>.</param>
/// <param name="Delta">The later value less the earlier, or <c>null</c> when either is.</param>
/// <param name="Moved">Whether the two values differ.</param>
public sealed record ValuationMethodMove(
    string Scenario,
    string Method,
    string Label,
    decimal? From,
    decimal? To,
    decimal? Delta,
    bool Moved);

/// <summary>One authored parameter that differs between two set versions (<c>WAVE-4.8</c>, <c>WI-0254</c>).</summary>
/// <param name="Parameter">The parameter's name, such as <c>scenarios[Base].discountRate</c>.</param>
/// <param name="From">Its earlier value, formatted invariantly.</param>
/// <param name="To">Its later value.</param>
public sealed record ValuationSetParameterChange(string Parameter, string From, string To);

/// <summary>
/// What both sides of the comparison say about the authored set (<c>WAVE-4.8</c>, <c>WI-0254</c>): the two versions, whether
/// their numbers are identical, and every parameter that differs.
/// </summary>
/// <param name="FromVersion">The earlier set version.</param>
/// <param name="ToVersion">The later set version.</param>
/// <param name="FromFingerprint">The earlier set's digest.</param>
/// <param name="ToFingerprint">The later set's digest.</param>
/// <param name="SameParameters">Whether the two versions carry the same numbers.</param>
/// <param name="Changes">Every parameter that differs, in the rules' fixed order.</param>
public sealed record ValuationSetComparisonModel(
    int FromVersion,
    int ToVersion,
    string FromFingerprint,
    string ToFingerprint,
    bool SameParameters,
    IReadOnlyList<ValuationSetParameterChange> Changes);

/// <summary>
/// The price move between the two recorded rows (<c>WAVE-4.8</c>, <c>WI-0254</c>): the closes, the change and the sentence that
/// says whether it moved any method.
/// </summary>
/// <param name="FromClose">The earlier row's close, or <c>null</c> when it recorded none.</param>
/// <param name="FromSession">The earlier close's session, or <c>null</c>.</param>
/// <param name="ToClose">The later row's close, or <c>null</c>.</param>
/// <param name="ToSession">The later close's session, or <c>null</c>.</param>
/// <param name="Amount">The later close less the earlier, or <c>null</c>.</param>
/// <param name="Percent">That amount as a percentage of the earlier close, or <c>null</c>.</param>
/// <param name="Direction">The direction as a word — <c>up</c>, <c>down</c> or <c>level</c> — or <c>null</c>.</param>
/// <param name="Moved">Whether the close differs.</param>
/// <param name="Statement">One sentence saying what the close did, and whether it moved a method.</param>
public sealed record ValuationPriceMove(
    decimal? FromClose,
    DateTime? FromSession,
    decimal? ToClose,
    DateTime? ToSession,
    decimal? Amount,
    decimal? Percent,
    string? Direction,
    bool Moved,
    string Statement);

/// <summary>
/// What changed between two recorded assessments, and what did not (<c>WAVE-4.8</c>, <c>WI-0254</c>, PIQ 09 §5.6): the methods
/// whose values moved, the parameters that differ between the set versions, and the price move that changed no method.
/// </summary>
/// <param name="IsComparable">Whether two recorded assessments were compared.</param>
/// <param name="FromAssessmentId">The earlier row's identity, or <c>null</c>.</param>
/// <param name="FromCalculatedAt">When the earlier row was recorded, or <c>null</c>.</param>
/// <param name="ToAssessmentId">The later row's identity, or <c>null</c>.</param>
/// <param name="ToCalculatedAt">When the later row was recorded, or <c>null</c>.</param>
/// <param name="NothingChanged">Whether the inputs, the set and the close are all identical.</param>
/// <param name="Summary">One sentence saying what moved, or that nothing did.</param>
/// <param name="MovedMethods">The method values that differ.</param>
/// <param name="UnchangedMethods">The method values that did not.</param>
/// <param name="SetChange">The set comparison, or <c>null</c> when the set could not be read.</param>
/// <param name="PriceMove">The price move between the two rows.</param>
/// <param name="Note">What a comparison is, and what it is not.</param>
/// <param name="Absence">Why no comparison was made, or <c>null</c> when one was.</param>
public sealed record ValuationComparisonModel(
    bool IsComparable,
    Guid? FromAssessmentId,
    DateTimeOffset? FromCalculatedAt,
    Guid? ToAssessmentId,
    DateTimeOffset? ToCalculatedAt,
    bool NothingChanged,
    string Summary,
    IReadOnlyList<ValuationMethodMove> MovedMethods,
    IReadOnlyList<ValuationMethodMove> UnchangedMethods,
    ValuationSetComparisonModel? SetChange,
    ValuationPriceMove PriceMove,
    string Note,
    string? Absence);

/// <summary>
/// PIQ 09 §5.6's question — reassess on what the business did, not on what the price did — answered by comparing two recorded
/// assessments (<c>WAVE-4.8</c>, <c>WI-0254</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>It compares; it does not watch.</b> The comparison is a pure function of two recorded rows and the two set versions they
/// name. It subscribes to nothing, pushes nothing and produces no alert: a reader asks for it, and the answer says what moved
/// (<c>D9</c>).
/// </para>
/// <para>
/// <b>The input change is the evidence fingerprint.</b> The fingerprint covers the aggregates and the cohort (and names the set
/// version), so two equal fingerprints mean no method's inputs moved. It deliberately excludes the close (<c>DEC-184</c>), so
/// the close is compared on its own — which is exactly what lets the answer say *the price moved and nothing else did*.
/// </para>
/// <para>
/// <b>Nothing changed is an answer, not an empty list.</b> A comparison that hides its finding in an empty collection invites a
/// reader to assume the worst; this one says it in a sentence.
/// </para>
/// </remarks>
public static class ValuationComparisonCalculator
{
    /// <summary>Decimal places a served money move carries.</summary>
    public const int ValueDecimalPlaces = 4;

    /// <summary>Decimal places a served percentage carries.</summary>
    public const int PercentDecimalPlaces = 4;

    /// <summary>The direction word served when the close rose.</summary>
    public const string DirectionUp = "up";

    /// <summary>The direction word served when the close fell.</summary>
    public const string DirectionDown = "down";

    /// <summary>The direction word served when the close did not move.</summary>
    public const string DirectionLevel = "level";

    /// <summary>What a comparison is, and what it is not.</summary>
    public const string MethodNote =
        "A comparison is two recorded assessments read side by side: the methods whose values moved, the authored parameters that " +
        "differ, and the close that moved on its own. It is not an alert, a notification or a signal — the platform recomputes " +
        "nothing here, and it recommends nothing.";

    /// <summary>What the comparison says when the two rows read the same inputs, the same set and the same close.</summary>
    public const string NothingChangedStatement =
        "Nothing changed: both assessments were computed from the same recorded inputs, the same assumption set and the same " +
        "close, so there is nothing to reassess.";

    /// <summary>
    /// Compares two recorded assessments and the two set versions they name.
    /// </summary>
    /// <param name="from">The earlier recorded row.</param>
    /// <param name="to">The later recorded row.</param>
    /// <param name="fromSet">The earlier row's set, or <c>null</c> when it cannot be read.</param>
    /// <param name="toSet">The later row's set, or <c>null</c>.</param>
    /// <returns>What moved, what did not, and the sentence that says so.</returns>
    /// <exception cref="ArgumentNullException">A snapshot is null.</exception>
    public static ValuationComparisonModel Compare(
        ValuationAssessmentSnapshot from,
        ValuationAssessmentSnapshot to,
        ValuationSetSnapshot? fromSet,
        ValuationSetSnapshot? toSet)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        var (moved, unchanged) = MethodMoves(from, to);
        var setChange = fromSet is not null && toSet is not null ? DiffSets(fromSet, toSet) : null;
        var priceMove = PriceMove(from, to, moved.Count == 0);

        var nothingChanged = string.Equals(from.EvidenceFingerprint, to.EvidenceFingerprint, StringComparison.Ordinal) &&
                             setChange is { SameParameters: true } &&
                             !priceMove.Moved;

        return new ValuationComparisonModel(
            true,
            from.AssessmentId,
            from.CalculatedAt,
            to.AssessmentId,
            to.CalculatedAt,
            nothingChanged,
            Summary(from, to, moved, setChange, priceMove, nothingChanged),
            moved,
            unchanged,
            setChange,
            priceMove,
            MethodNote,
            null);
    }

    /// <summary>
    /// The comparison a read serves when it has fewer than two recorded assessments: the absence, named.
    /// </summary>
    /// <param name="absence">Why there is nothing to compare.</param>
    /// <returns>A comparison that is not comparable, carrying the reason.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="absence"/> is null.</exception>
    public static ValuationComparisonModel Absent(string absence)
    {
        ArgumentNullException.ThrowIfNull(absence);

        return new(
            false,
            null,
            null,
            null,
            null,
            false,
            absence,
            [],
            [],
            null,
            new(null, null, null, null, null, null, null, false, absence),
            MethodNote,
            absence);
    }

    /// <summary>
    /// Every method reading that differs between the two rows, and every one that does not — joined by scenario and method, so a
    /// method that appears on one side only is a move rather than a missing row.
    /// </summary>
    private static (IReadOnlyList<ValuationMethodMove> Moved, IReadOnlyList<ValuationMethodMove> Unchanged) MethodMoves(
        ValuationAssessmentSnapshot from,
        ValuationAssessmentSnapshot to)
    {
        var keys = from.Methods
            .Select(method => (method.Scenario, method.Method))
            .Concat(to.Methods.Select(method => (method.Scenario, method.Method)))
            .Distinct()
            .OrderBy(key => ScenarioOrder(key.Scenario))
            .ThenBy(key => key.Method, StringComparer.Ordinal)
            .ToArray();

        var moved = new List<ValuationMethodMove>();
        var unchanged = new List<ValuationMethodMove>();

        foreach (var key in keys)
        {
            var earlier = from.Methods.FirstOrDefault(method =>
                string.Equals(method.Scenario, key.Scenario, StringComparison.Ordinal) &&
                string.Equals(method.Method, key.Method, StringComparison.Ordinal));

            var later = to.Methods.FirstOrDefault(method =>
                string.Equals(method.Scenario, key.Scenario, StringComparison.Ordinal) &&
                string.Equals(method.Method, key.Method, StringComparison.Ordinal));

            var differs = earlier?.PerShareValue != later?.PerShareValue;
            var delta = earlier?.PerShareValue is { } before && later?.PerShareValue is { } after
                ? Round(after - before, ValueDecimalPlaces)
                : (decimal?)null;

            var move = new ValuationMethodMove(
                key.Scenario,
                key.Method,
                later?.Label ?? earlier?.Label ?? key.Method,
                earlier?.PerShareValue,
                later?.PerShareValue,
                delta,
                differs);

            (differs ? moved : unchanged).Add(move);
        }

        return (moved, unchanged);
    }

    /// <summary>
    /// Every authored parameter that differs between the two set versions, in the rules' fixed order: the set-level numbers
    /// first, then each scenario's five, so a reader can follow a replacement.
    /// </summary>
    private static ValuationSetComparisonModel DiffSets(ValuationSetSnapshot from, ValuationSetSnapshot to)
    {
        var changes = new List<ValuationSetParameterChange>();

        Add(changes, "horizonYears", Number(from.HorizonYears), Number(to.HorizonYears));
        Add(changes, "terminalGrowthRate", Rate(from.TerminalGrowthRate), Rate(to.TerminalGrowthRate));
        Add(changes, "marginOfSafety", Rate(from.MarginOfSafety), Rate(to.MarginOfSafety));
        Add(changes, "preferredEquity", Number(from.PreferredEquity), Number(to.PreferredEquity));
        Add(changes, "intangibles", Number(from.Intangibles), Number(to.Intangibles));
        Add(changes, "methodWeights.peerMultiple", Rate(from.PeerWeight), Rate(to.PeerWeight));
        Add(changes, "methodWeights.discountedCashFlow", Rate(from.CashFlowWeight), Rate(to.CashFlowWeight));
        Add(changes, "methodWeights.dividendDiscount", Rate(from.DividendWeight), Rate(to.DividendWeight));

        foreach (var kind in new[] { "Bear", "Base", "Bull" })
        {
            var earlier = from.Scenarios.FirstOrDefault(scenario =>
                string.Equals(scenario.Kind, kind, StringComparison.OrdinalIgnoreCase));
            var later = to.Scenarios.FirstOrDefault(scenario =>
                string.Equals(scenario.Kind, kind, StringComparison.OrdinalIgnoreCase));

            if (earlier is null && later is null)
            {
                continue;
            }

            Add(changes, $"scenarios[{kind}].probability", Rate(earlier?.Probability), Rate(later?.Probability));
            Add(changes, $"scenarios[{kind}].growthRate", Rate(earlier?.GrowthRate), Rate(later?.GrowthRate));
            Add(changes, $"scenarios[{kind}].discountRate", Rate(earlier?.DiscountRate), Rate(later?.DiscountRate));
            Add(changes, $"scenarios[{kind}].peerMultiple", Rate(earlier?.PeerMultiple), Rate(later?.PeerMultiple));
            Add(changes, $"scenarios[{kind}].dividendGrowthRate", Rate(earlier?.DividendGrowthRate), Rate(later?.DividendGrowthRate));
        }

        return new(
            from.Version,
            to.Version,
            from.Fingerprint,
            to.Fingerprint,
            string.Equals(from.Fingerprint, to.Fingerprint, StringComparison.Ordinal),
            changes);
    }

    private static void Add(
        List<ValuationSetParameterChange> changes,
        string parameter,
        string from,
        string to)
    {
        if (!string.Equals(from, to, StringComparison.Ordinal))
        {
            changes.Add(new(parameter, from, to));
        }
    }

    /// <summary>
    /// The close's move between the two rows, and the sentence that says whether it moved a method. A row that recorded no close
    /// is an absence, never a zero.
    /// </summary>
    private static ValuationPriceMove PriceMove(
        ValuationAssessmentSnapshot from,
        ValuationAssessmentSnapshot to,
        bool methodsUnchanged)
    {
        if (from.LastClose is not { } earlier || to.LastClose is not { } later)
        {
            return new(
                from.LastClose,
                from.LastSession,
                to.LastClose,
                to.LastSession,
                null,
                null,
                null,
                false,
                "No price move is compared: one of the two rows recorded no close, so the distance between them is absent " +
                "rather than zero.");
        }

        var amount = Round(later - earlier, ValueDecimalPlaces);
        var percent = earlier == 0m ? (decimal?)null : Round(amount / earlier * 100m, PercentDecimalPlaces);
        var direction = amount > 0m ? DirectionUp : amount < 0m ? DirectionDown : DirectionLevel;

        var statement = direction == DirectionLevel
            ? "The close did not move between the two recorded rows, so there is no price move to weigh."
            : methodsUnchanged
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $"The close moved {Math.Abs(percent ?? 0m):0.0000}% {direction} between the two recorded rows, and no method's value changed: a price move is not a reason to reassess (PIQ 09 §5.6).")
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"The close moved {Math.Abs(percent ?? 0m):0.0000}% {direction}; a method's value also moved, and the methods are what the reassessment is about.");

        return new(
            earlier,
            from.LastSession,
            later,
            to.LastSession,
            amount,
            percent,
            direction,
            amount != 0m,
            statement);
    }

    private static string Summary(
        ValuationAssessmentSnapshot from,
        ValuationAssessmentSnapshot to,
        IReadOnlyList<ValuationMethodMove> moved,
        ValuationSetComparisonModel? setChange,
        ValuationPriceMove priceMove,
        bool nothingChanged)
    {
        if (nothingChanged)
        {
            return NothingChangedStatement;
        }

        var parts = new List<string>(3);

        if (moved.Count > 0)
        {
            parts.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{moved.Count} method value(s) moved"));
        }
        else
        {
            parts.Add("no method value moved");
        }

        if (setChange is { SameParameters: false })
        {
            parts.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"the assumption set was replaced (version {setChange.FromVersion} → {setChange.ToVersion}) and {setChange.Changes.Count} parameter(s) differ"));
        }
        else if (setChange is { SameParameters: true })
        {
            parts.Add("the assumption set was not re-authored");
        }

        if (priceMove.Moved)
        {
            parts.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"the close moved {priceMove.Percent:0.####}% and changed no method"));
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"Between the assessments of {from.CalculatedAt:yyyy-MM-dd HH:mm} and {to.CalculatedAt:yyyy-MM-dd HH:mm}: {string.Join("; ", parts)}.");
    }

    private static int ScenarioOrder(string scenario) => scenario switch
    {
        "Bear" => 0,
        "Base" => 1,
        "Bull" => 2,
        _ => 3,
    };

    private static string Number(decimal value) => value.ToString("0.############################", CultureInfo.InvariantCulture);

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Rate(decimal? value) =>
        value is { } number ? number.ToString("0.######", CultureInfo.InvariantCulture) : "—";

    private static string Rate(decimal value) => Rate((decimal?)value);

    private static decimal Round(decimal value, int decimalPlaces) =>
        Math.Round(value, decimalPlaces, MidpointRounding.AwayFromZero);
}
