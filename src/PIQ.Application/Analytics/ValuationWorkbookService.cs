using System.Globalization;
using System.Text;
using PIQ.Domain.Analytics;

namespace PIQ.Application.Analytics;

/// <summary>One row of the exported workbook (<c>WAVE-4.12</c>, <c>WI-0264</c>): the section, the item and its served value.</summary>
/// <param name="Section">The workbook section: <c>Summary</c>, <c>Inputs</c>, <c>Peers</c>, <c>Scenarios</c>, <c>Calculations</c> or <c>Sources</c>.</param>
/// <param name="Item">The row's item, in the sample workbook's words.</param>
/// <param name="Value">The served value, or the named absence.</param>
/// <param name="Unit">The unit, when the value has one.</param>
/// <param name="Source">Where the value came from, or the platform's basis.</param>
/// <param name="AsOf">The date the value describes, when it has one.</param>
public sealed record ValuationWorkbookRow(
    string Section,
    string Item,
    string Value,
    string? Unit,
    string? Source,
    string? AsOf);

/// <summary>
/// The recorded assessment as the six-section workbook (<c>WAVE-4.12</c>, <c>WI-0264</c>): the rows and the file name, in the
/// sample workbook's section order.
/// </summary>
/// <param name="FileName">The file the reader downloads.</param>
/// <param name="Rows">Every row, section by section.</param>
public sealed record ValuationWorkbook(string FileName, IReadOnlyList<ValuationWorkbookRow> Rows);

/// <summary>The answer to one export attempt (<c>WAVE-4.12</c>): the workbook, or the status and sentence that refused it.</summary>
/// <param name="StatusCode">The status the route answers with.</param>
/// <param name="Workbook">The workbook after a successful build.</param>
/// <param name="Problem">Why nothing was exported, when nothing was.</param>
public sealed record ValuationWorkbookResult(int StatusCode, ValuationWorkbook? Workbook, string? Problem);

/// <summary>Builds the recorded assessment's workbook (<c>WAVE-4.12</c>, <c>WI-0264</c>).</summary>
public interface IValuationWorkbookService
{
    /// <summary>Builds the six sections from what the platform recorded.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The workbook, or the status and sentence that refused it.</returns>
    Task<ValuationWorkbookResult> BuildAsync(Guid opportunityId, CancellationToken cancellationToken = default);
}

/// <summary>
/// The workbook export (<c>WAVE-4.12</c>, <c>WI-0264</c>): the sample's six sections built from the **recorded** assessment, its
/// set, its peers, its inputs and its sources. The path is the one the decision accepts — a **CSV** the reader assembles — so the
/// runtime gains no dependency; the same assessment exports byte-for-byte the same rows.
/// </summary>
public sealed class ValuationWorkbookService : IValuationWorkbookService
{
    /// <summary>Longest caveat the export carries, matching the peer column.</summary>
    public const int MaximumCaveatLength = 512;

    private readonly IValuationAssessmentService _assessments;
    private readonly IValuationAssumptionService _assumptions;
    private readonly IValuationInputService _inputs;

    /// <summary>Creates the service.</summary>
    /// <param name="assessments">The recorded assessment read.</param>
    /// <param name="assumptions">The authored set read, with its peers and its version.</param>
    /// <param name="inputs">The record's inputs, with their provenance.</param>
    public ValuationWorkbookService(
        IValuationAssessmentService assessments,
        IValuationAssumptionService assumptions,
        IValuationInputService inputs)
    {
        ArgumentNullException.ThrowIfNull(assessments);
        ArgumentNullException.ThrowIfNull(assumptions);
        ArgumentNullException.ThrowIfNull(inputs);

        _assessments = assessments;
        _assumptions = assumptions;
        _inputs = inputs;
    }

    /// <inheritdoc />
    public async Task<ValuationWorkbookResult> BuildAsync(Guid opportunityId, CancellationToken cancellationToken = default)
    {
        var read = await _assessments.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (read is null)
        {
            return new(404, null, $"No opportunity is recorded with identifier '{opportunityId}'.");
        }

        if (read.Assessment is not { } assessment)
        {
            return new(409, null, read.Absence ?? "No assessment is recorded, so there is no workbook to build.");
        }

        var set = await _assumptions.GetActiveAsync(opportunityId, cancellationToken).ConfigureAwait(false);
        var inputs = await _inputs.GetInputsAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (set is not null && Review(set) is { } review)
        {
            return new(409, null, review);
        }

        var rows = new List<ValuationWorkbookRow>(64);

        rows.AddRange(Summary(read, assessment, set));
        rows.AddRange(Inputs(inputs));
        rows.AddRange(Peers(set));
        rows.AddRange(Scenarios(set));
        rows.AddRange(Calculations(assessment));
        rows.AddRange(Sources(read, assessment, set));

        return new(201, new($"{read.Symbol}-valuation-{assessment.CalculatedAt:yyyyMMdd-HHmmss}.csv", rows), null);
    }

    /// <summary>
    /// The platform's review sentence when the authored set cannot produce a weighted value (<c>WAVE-4.12</c>): both sums are named
    /// and the export refuses, as the sample workbook's Review row does.
    /// </summary>
    /// <param name="set">The current authored set.</param>
    /// <returns>The sentence, or <c>null</c>.</returns>
    public static string? Review(ValuationAssumptionSetModel set)
    {
        ArgumentNullException.ThrowIfNull(set);

        var weights = set.PeerMultipleWeight + set.DiscountedCashFlowWeight + set.DividendDiscountWeight;
        var probabilities = set.Scenarios.Sum(scenario => scenario.Probability);
        var tolerance = ValuationAssumptionRules.SumTolerance;

        if (Math.Abs(weights - 1m) > tolerance || Math.Abs(probabilities - 1m) > tolerance)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"The authored method weights sum to {weights:0.####} and the probabilities to {probabilities:0.####}, not 1 each: the workbook is not exported from a contract nobody signed.");
        }

        return null;
    }

    private static IEnumerable<ValuationWorkbookRow> Summary(
        ValuationAssessmentRead read,
        ValuationAssessmentModel assessment,
        ValuationAssumptionSetModel? set)
    {
        yield return Row("Summary", "Symbol", read.Symbol, null, "the canonical opportunity", null);
        yield return Row("Summary", "Reference close", Number(read.MaximumPrice?.LastClose), "per share", "the last recorded session", Date(read.MaximumPrice?.LastSession));
        yield return Row("Summary", "Base composite", Number(assessment.BaseComposite), "per share", "the recorded assessment", Instant(assessment.CalculatedAt));
        yield return Row("Summary", "Weighted value", Number(assessment.WeightedValue), "per share", "the recorded assessment", Instant(assessment.CalculatedAt));
        yield return Row("Summary", "Margin of safety", Fraction(set?.MarginOfSafety), "fraction", "the authored set", set is null ? null : $"version {set.Version}");
        yield return Row("Summary", "Maximum entry price", Number(read.MaximumPrice?.MaximumPrice), "per share", "weighted × (1 − margin), on the platform", Instant(assessment.CalculatedAt));
        yield return Row("Summary", "Required price change", Number(read.MaximumPrice?.DistancePercent), "percent", "the distance from the close, labelled a distance", Date(read.MaximumPrice?.LastSession));
        yield return Row("Summary", "Disclosure", read.Disclosure, null, "the platform", null);
    }

    private static IEnumerable<ValuationWorkbookRow> Inputs(ValuationInputsModel? inputs)
    {
        if (inputs is null)
        {
            yield return Row("Inputs", "Inputs", "not read", null, "the coverage read", null);
            yield break;
        }

        foreach (var input in inputs.Inputs)
        {
            yield return Row(
                "Inputs",
                input.Name,
                Number(input.Value) ?? input.Absence ?? "absent",
                null,
                $"{input.Kind} / {input.Status}{(string.IsNullOrWhiteSpace(input.Basis) ? string.Empty : " — " + input.Basis)}",
                Date(input.AsOf));
        }
    }

    private static IEnumerable<ValuationWorkbookRow> Peers(ValuationAssumptionSetModel? set)
    {
        if (set is null || set.Peers.Count == 0)
        {
            yield return Row("Peers", "Peers", "none authored", null, "the tracked cohort is the cohort when the set names no peers", null);
            yield break;
        }

        foreach (var peer in set.Peers)
        {
            yield return Row(
                "Peers",
                $"{peer.Symbol} {peer.Metric}",
                Number(peer.Multiple) ?? "absent",
                "multiple",
                $"{peer.Source}{(string.IsNullOrWhiteSpace(peer.Caveat) ? string.Empty : " — " + peer.Caveat)}",
                Date(peer.AsOf));
        }
    }

    private static IEnumerable<ValuationWorkbookRow> Scenarios(ValuationAssumptionSetModel? set)
    {
        if (set is null)
        {
            yield return Row("Scenarios", "Set", "none recorded", null, "the authored set", null);
            yield break;
        }

        foreach (var scenario in set.Scenarios)
        {
            yield return Row("Scenarios", $"{scenario.Kind} probability", Number(scenario.Probability), "fraction", "the authored set", $"version {set.Version}");
            yield return Row("Scenarios", $"{scenario.Kind} growth", Number(scenario.GrowthRate), "fraction", "the authored set", $"version {set.Version}");
            yield return Row("Scenarios", $"{scenario.Kind} discount rate", Number(scenario.DiscountRate), "fraction", "the authored set", $"version {set.Version}");
            yield return Row("Scenarios", $"{scenario.Kind} peer multiple", Number(scenario.PeerMultiple), "multiple", "the authored set", $"version {set.Version}");
            yield return Row("Scenarios", $"{scenario.Kind} dividend growth", Number(scenario.DividendGrowthRate), "fraction", "the authored set", $"version {set.Version}");
        }

        var weights = set.PeerMultipleWeight + set.DiscountedCashFlowWeight + set.DividendDiscountWeight;
        var probabilities = set.Scenarios.Sum(scenario => scenario.Probability);

        yield return Row("Scenarios", "Method weights sum", Number(weights), "fraction", "must equal 1", $"version {set.Version}");
        yield return Row("Scenarios", "Probabilities sum", Number(probabilities), "fraction", "must equal 1", $"version {set.Version}");
    }

    private static IEnumerable<ValuationWorkbookRow> Calculations(ValuationAssessmentModel assessment)
    {
        foreach (var scenario in assessment.Scenarios)
        {
            yield return Row(
                "Calculations",
                $"{scenario.Kind} composite",
                Number(scenario.Composite) ?? scenario.Absence ?? "absent",
                "per share",
                $"{scenario.MethodCount} method(s), weighted share {scenario.WeightedShare:0.####}",
                Instant(assessment.CalculatedAt));

            foreach (var method in scenario.Methods)
            {
                yield return Row(
                    "Calculations",
                    $"{scenario.Kind} {method.Method}",
                    Number(method.PerShareValue) ?? method.Absence ?? "absent",
                    "per share",
                    $"{method.Label} — weight {method.Weight:0.####}",
                    Instant(assessment.CalculatedAt));
            }
        }
    }

    private static IEnumerable<ValuationWorkbookRow> Sources(
        ValuationAssessmentRead read,
        ValuationAssessmentModel assessment,
        ValuationAssumptionSetModel? set)
    {
        yield return Row("Sources", "Assessment", assessment.AssessmentId.ToString(), null, "the recorded row", Instant(assessment.CalculatedAt));
        yield return Row("Sources", "Assumption set", assessment.AssumptionSetId.ToString(), null, $"set and version {assessment.AssumptionSetVersion}", Instant(assessment.CalculatedAt));
        yield return Row("Sources", "Set fingerprint", assessment.AssumptionSetFingerprint, null, "the authored content's digest", null);
        yield return Row("Sources", "Evidence fingerprint", assessment.EvidenceFingerprint, null, "the inputs the arithmetic read — the close is outside it", null);
        yield return Row("Sources", "Author", assessment.Author, null, "the principal that ran the assessment", Instant(assessment.CalculatedAt));
        yield return Row("Sources", "Rules", "valuation-v1 (PIQ 09 §3–5)", null, "the arithmetic the assessment used; the cup-and-handle rule set is not a valuation input", null);
        yield return Row("Sources", "External figure", read.ExternalTarget.IsPresent ? Number(read.ExternalTarget.Value) ?? "present" : read.ExternalTarget.Absence ?? "absent", null, read.ExternalTarget.Source ?? "no snapshot", Date(read.ExternalTarget.AsOf));
    }

    private static ValuationWorkbookRow Row(
        string section,
        string item,
        string? value,
        string? unit,
        string? source,
        string? asOf) =>
        new(section, item, value ?? "absent", unit, source, asOf);

    private static string? Number(decimal? value) =>
        value is { } number ? number.ToString("0.############################", CultureInfo.InvariantCulture) : null;

    private static string? Fraction(decimal? value) =>
        value is { } number ? number.ToString("0.######", CultureInfo.InvariantCulture) : null;

    private static string? Date(DateTime? value) =>
        value is { } date ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;

    private static string? Date(DateTimeOffset? value) =>
        value is { } date ? date.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;

    private static string Instant(DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}

/// <summary>
/// Writes the workbook rows as RFC 4180 comma-separated text (<c>WAVE-4.12</c>, <c>WI-0264</c>): one header, then every row in
/// the sections' fixed order, with the invariant formatting and the quoting a spreadsheet reads. Pure: the same rows produce the
/// same bytes, which is what "two exports are byte-identical" means.
/// </summary>
public static class ValuationWorkbookCsv
{
    /// <summary>The header the exported file carries.</summary>
    public const string Header = "Section,Item,Value,Unit,Source,AsOf";

    /// <summary>Writes the rows as CSV text.</summary>
    /// <param name="workbook">The workbook.</param>
    /// <returns>The text, with a trailing newline.</returns>
    /// <exception cref="ArgumentNullException">The workbook is null.</exception>
    public static string Write(ValuationWorkbook workbook)
    {
        ArgumentNullException.ThrowIfNull(workbook);

        var builder = new StringBuilder(Header).Append('\n');

        foreach (var row in workbook.Rows)
        {
            builder.Append(Escape(row.Section)).Append(',')
                .Append(Escape(row.Item)).Append(',')
                .Append(Escape(row.Value)).Append(',')
                .Append(Escape(row.Unit)).Append(',')
                .Append(Escape(row.Source)).Append(',')
                .Append(Escape(row.AsOf)).Append('\n');
        }

        return builder.ToString();
    }

    /// <summary>Quotes a field containing a comma, a quote or a line break, doubling its quotes (RFC 4180).</summary>
    /// <param name="value">The field, or <c>null</c>.</param>
    /// <returns>The field as CSV.</returns>
    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Contains(',', StringComparison.Ordinal) ||
               value.Contains('"', StringComparison.Ordinal) ||
               value.Contains('\n', StringComparison.Ordinal) ||
               value.Contains('\r', StringComparison.Ordinal)
            ? '"' + value.Replace("\"", "\"\"", StringComparison.Ordinal) + '"'
            : value;
    }
}
