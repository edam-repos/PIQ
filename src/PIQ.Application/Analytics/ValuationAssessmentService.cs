using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.Analytics;

/// <summary>
/// The reason an assessment is being recorded, as the caller submits it (<c>WAVE-4.5</c>, <c>WI-0249</c>).
/// </summary>
/// <param name="Rationale">
/// Why the assessment exists, in the author's words. Required: a recorded value is an opinion someone will be asked about, and
/// an unstated reason cannot be audited (the <c>DEC-179</c> posture).
/// </param>
public sealed record ValuationAssessmentDraft(string? Rationale);

/// <summary>
/// One recorded spectrum as the API serves it (<c>WAVE-4.5</c>, <c>WI-0249</c>): the row's numbers, the per-method detail that
/// produced them, and the set version they belong to.
/// </summary>
/// <param name="AssessmentId">The row's identity.</param>
/// <param name="OpportunityId">The opportunity it describes.</param>
/// <param name="AssumptionSetId">The set it read.</param>
/// <param name="AssumptionSetVersion">That set's version, recorded so a value can never be attributed to the wrong inputs.</param>
/// <param name="AssumptionSetFingerprint">Digest of that version's authored content.</param>
/// <param name="IsAssessable">Whether the spectrum produced a probability-weighted value.</param>
/// <param name="BearComposite">The bear case's weighted composite, or <c>null</c>.</param>
/// <param name="BaseComposite">The base case's weighted composite, or <c>null</c>.</param>
/// <param name="BullComposite">The bull case's weighted composite, or <c>null</c>.</param>
/// <param name="WeightedValue">The probability-weighted value, or <c>null</c>.</param>
/// <param name="ScenarioCount">How many scenarios the weighted value used.</param>
/// <param name="ProbabilityMass">The authored probability the weighted value used.</param>
/// <param name="Dispersion">The weighted standard deviation about the weighted value, or <c>null</c>.</param>
/// <param name="RangeLow">The lowest scenario composite, or <c>null</c>.</param>
/// <param name="RangeHigh">The highest scenario composite, or <c>null</c>.</param>
/// <param name="Disagreement">The spread between the base case's methods, or <c>null</c>.</param>
/// <param name="DisagreementPercent">That spread as a percentage of the base composite, or <c>null</c>.</param>
/// <param name="BaseMethodCount">How many methods the disagreement was measured over.</param>
/// <param name="FloorPerShare">The liquidation floor per share, beside the spectrum and never weighted, or <c>null</c>.</param>
/// <param name="Scenarios">The recorded per-method detail, one row per scenario.</param>
/// <param name="EvidenceFingerprint">Digest of exactly the inputs the arithmetic read.</param>
/// <param name="Rationale">Why the assessment was recorded, in the author's words.</param>
/// <param name="Author">Principal that ran it.</param>
/// <param name="CalculatedAt">Instant it was recorded (UTC).</param>
public sealed record ValuationAssessmentModel(
    Guid AssessmentId,
    Guid OpportunityId,
    Guid AssumptionSetId,
    int AssumptionSetVersion,
    string AssumptionSetFingerprint,
    bool IsAssessable,
    decimal? BearComposite,
    decimal? BaseComposite,
    decimal? BullComposite,
    decimal? WeightedValue,
    int ScenarioCount,
    decimal? ProbabilityMass,
    decimal? Dispersion,
    decimal? RangeLow,
    decimal? RangeHigh,
    decimal? Disagreement,
    decimal? DisagreementPercent,
    int BaseMethodCount,
    decimal? FloorPerShare,
    IReadOnlyList<ValuationSpectrumScenario> Scenarios,
    string EvidenceFingerprint,
    string Rationale,
    string Author,
    DateTimeOffset CalculatedAt);

/// <summary>
/// The assessment read of one opportunity (<c>WAVE-4.5</c>, <c>WI-0249</c>; extended by <c>WAVE-4.6</c>, <c>WI-0250</c>): the
/// latest recorded spectrum, the buy arithmetic derived from it, or the named absence saying why there is none.
/// </summary>
/// <param name="OpportunityId">The opportunity read.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Assessment">The latest recorded assessment, or <c>null</c> when none is recorded.</param>
/// <param name="Absence">Why none is recorded, or <c>null</c> when one is.</param>
/// <param name="Note">What a recorded assessment is, and what it is not.</param>
/// <param name="MaximumPrice">
/// PIQ 09 §5.4's arithmetic over the recorded assessment — the maximum price at the weighted value and at each scenario, with
/// the last close and the distance beside it — or <c>null</c> when no assessment is recorded. It is derived on every read from
/// the recorded rows, never stored: only the composites are recorded, and the close is a fact of the session that moves.
/// </param>
/// <param name="Sensitivity">
/// The discounted cash flow's nine-cell grid for the base case (<c>WAVE-4.7</c>, <c>WI-0290</c>), derived on read from the record
/// and the set version the assessment names — the recorded row holds the method's value, not the cells that produced it — or
/// <c>null</c> when no assessment is recorded.
/// </param>
/// <param name="Disclosure">
/// The sentence every valuation answer carries: the number is the multiplication of the analyst's own inputs, and the platform
/// recommends nothing (<c>DEC-111</c>, <c>DEC-173</c>, <c>DEC-185</c>).
/// </param>
public sealed record ValuationAssessmentRead(
    Guid OpportunityId,
    string Symbol,
    ValuationAssessmentModel? Assessment,
    string? Absence,
    string Note,
    ValuationMaximumPriceModel? MaximumPrice,
    ValuationSensitivityModel? Sensitivity,
    string Disclosure);

/// <summary>The answer to one recording attempt: the row, or the status and sentence a caller is answered with.</summary>
/// <param name="StatusCode">The status the route answers with.</param>
/// <param name="Assessment">The recorded assessment after a successful write.</param>
/// <param name="Problem">The one sentence naming why nothing was recorded, when nothing was.</param>
public sealed record ValuationAssessmentResult(
    int StatusCode,
    ValuationAssessmentModel? Assessment,
    string? Problem);

/// <summary>
/// Records PIQ 09 §4's spectrum and serves it back (<c>WAVE-4.5</c>, <c>WI-0249</c>): one immutable row per computation, and the
/// read that answers with the latest one or says why there is none.
/// </summary>
public interface IValuationAssessmentService
{
    /// <summary>Reads the latest assessment, or the named absence.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The read, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<ValuationAssessmentRead?> GetAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Computes the spectrum from the current authored set and records it as a new immutable row.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="draft">The submission, which carries the author's reason for recording it.</param>
    /// <param name="author">Principal recording it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded row, or the status and sentence that refused it.</returns>
    Task<ValuationAssessmentResult> RecordAsync(
        Guid opportunityId,
        ValuationAssessmentDraft? draft,
        string author,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Records what the four methods imply together (<c>WAVE-4.5</c>, <c>WI-0249</c>, <c>DEC-184</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>One write, no side effects.</b> The service reads the record's aggregates and the analyst's set, computes the spectrum
/// through <see cref="ValuationSpectrumCalculator"/>, and inserts one <see cref="ValuationAssessment"/> row. It writes no MOIF
/// score, no expectation, no thesis state and no recommendation: the assessment is arithmetic over authored inputs
/// (<c>DEC-111</c>, <c>DEC-173</c>).
/// </para>
/// <para>
/// <b>The set is named, and it is the set that was read.</b> The identifier recorded on the row is read from the store beside the
/// version the inputs carried, and the two are compared: a set re-authored between the two reads would otherwise let a value be
/// attributed to inputs that did not produce it, and the caller is told to run the assessment again instead.
/// </para>
/// <para>
/// <b>Nothing is fabricated.</b> An opportunity with no active set is a <b>409</b> naming that fact rather than an assessment over
/// defaults (<c>D6</c>); a set whose authored weights or probabilities no longer sum to one is refused for the same reason.
/// </para>
/// </remarks>
public sealed class ValuationAssessmentService : IValuationAssessmentService
{
    /// <summary>What the read is, stated once so no caller paraphrases it.</summary>
    public const string ReadNote =
        "A recorded assessment is arithmetic over the analyst's own inputs, kept so the number can be reproduced rather than " +
        "remembered: it names the assumption-set version it read, the methods that produced a value in each scenario, and the " +
        "evidence it used. It moves no score, creates no expectation and recommends nothing, and a re-run records another row " +
        "rather than rewriting this one.";

    /// <summary>What the read says when nothing is recorded.</summary>
    public const string AbsenceNote =
        "No assessment is recorded for this opportunity. The spectrum is computed from the current authored assumption set when " +
        "an account holding Analytics.Execute records one, so until then there is no number to read — and nothing is " +
        "substituted for it.";

    /// <summary>Longest rationale accepted, matching the column.</summary>
    public const int MaximumRationaleLength = 1024;

    private readonly SqlServerDbContext _db;
    private readonly IValuationMethodInputService _methods;
    private readonly IValuationInputService _coverage;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="db">System of record.</param>
    /// <param name="methods">The one input record the four methods read (<c>DEC-181</c>).</param>
    /// <param name="coverage">The cohort read the multiples are applied over (<c>DEC-183</c>).</param>
    /// <param name="timeProvider">Clock for the recorded instant.</param>
    public ValuationAssessmentService(
        SqlServerDbContext db,
        IValuationMethodInputService methods,
        IValuationInputService coverage,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(methods);
        ArgumentNullException.ThrowIfNull(coverage);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _db = db;
        _methods = methods;
        _coverage = coverage;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<ValuationAssessmentRead?> GetAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var symbol = await SymbolAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (symbol is null)
        {
            return null;
        }

        var latest = await _db.ValuationAssessments
            .AsNoTracking()
            .Where(assessment => assessment.OpportunityId == opportunityId)
            .OrderByDescending(assessment => assessment.CalculatedAt)
            .ThenByDescending(assessment => assessment.AssessmentId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        // PIQ 09 §5.4 (WAVE-4.6, WI-0250, DEC-185): the maximum price is derived from the recorded row on every read, because
        // only the composites are recorded and the close is a fact of the session. The margin comes from the set the
        // assessment names — never the current set's — so a re-authored margin cannot silently re-price a recorded value.
        var maximumPrice = latest is null
            ? null
            : await MaximumPriceAsync(latest, symbol, cancellationToken).ConfigureAwait(false);

        var sensitivity = latest is null
            ? null
            : await SensitivityAsync(latest, cancellationToken).ConfigureAwait(false);

        return new ValuationAssessmentRead(
            opportunityId,
            symbol,
            latest is null ? null : Map(latest),
            latest is null ? AbsenceNote : null,
            ReadNote,
            maximumPrice,
            sensitivity,
            ValuationMaximumPriceCalculator.Disclosure);
    }

    /// <inheritdoc />
    public async Task<ValuationAssessmentResult> RecordAsync(
        Guid opportunityId,
        ValuationAssessmentDraft? draft,
        string author,
        CancellationToken cancellationToken = default)
    {
        var read = await _methods.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (read is null)
        {
            return new(404, null, $"No opportunity is recorded with identifier '{opportunityId}'.");
        }

        if (read.Inputs is not { } inputs)
        {
            return new(409, null, read.Absence ?? ValuationMethodInputService.NoSetNote);
        }

        if (Problem(draft) is { } refused)
        {
            return new(400, null, refused);
        }

        var cohort = await _coverage.GetCohortAsync(opportunityId, null, cancellationToken).ConfigureAwait(false);

        if (cohort is null)
        {
            return new(404, null, $"No opportunity is recorded with identifier '{opportunityId}'.");
        }

        var spectrum = ValuationSpectrumCalculator.Compute(inputs, PeerMultipleSetBuilder.From(cohort));

        if (spectrum.Refusal is { } refusal)
        {
            return new(409, null, refusal);
        }

        var set = await ActiveSetAsync(opportunityId, inputs.AssumptionSetVersion, cancellationToken).ConfigureAwait(false);

        if (set is null)
        {
            return new(
                409,
                null,
                $"The authored assumption set this assessment read (version {inputs.AssumptionSetVersion}) is no longer the current one: another version was recorded while the spectrum was being computed, so the value would name a set that did not produce it. Run the assessment again.");
        }

        var assessment = new ValuationAssessment
        {
            AssessmentId = Guid.NewGuid(),
            OpportunityId = opportunityId,
            AssumptionSetId = set.Value.AssumptionSetId,
            AssumptionSetVersion = inputs.AssumptionSetVersion,
            AssumptionSetFingerprint = inputs.AssumptionSetFingerprint,
            IsAssessable = spectrum.IsAssessable,
            BearComposite = CompositeOf(spectrum, ValuationScenarioKind.Bear),
            BaseComposite = CompositeOf(spectrum, ValuationScenarioKind.Base),
            BullComposite = CompositeOf(spectrum, ValuationScenarioKind.Bull),
            WeightedValue = spectrum.WeightedValue,
            ScenarioCount = spectrum.ScenarioCount,
            ProbabilityMass = spectrum.ProbabilityMass,
            Dispersion = spectrum.Dispersion,
            RangeLow = spectrum.RangeLow,
            RangeHigh = spectrum.RangeHigh,
            Disagreement = spectrum.Disagreement,
            DisagreementPercent = spectrum.DisagreementPercent,
            BaseMethodCount = spectrum.DisagreementMethodCount,
            FloorPerShare = spectrum.Floor?.PerShareValue,
            SpectrumJson = StoredSpectrum.Serialize(spectrum.Scenarios),
            EvidenceFingerprint = spectrum.EvidenceFingerprint,
            Rationale = draft!.Rationale!.Trim(),
            Author = author,
            CalculatedAt = _timeProvider.GetUtcNow(),
        };

        _db.ValuationAssessments.Add(assessment);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new(201, Map(assessment), null);
    }

    /// <summary>
    /// Why a submission cannot be recorded, or <c>null</c> when it can: the rationale is required and bounded, because a
    /// recorded value is an opinion someone will be asked about.
    /// </summary>
    /// <param name="draft">The submission, or <c>null</c> when the body was empty.</param>
    /// <returns>The one sentence that refuses it, or <c>null</c>.</returns>
    public static string? Problem(ValuationAssessmentDraft? draft)
    {
        var rationale = draft?.Rationale?.Trim() ?? string.Empty;

        if (rationale.Length == 0)
        {
            return "Every assessment records why it was made: an unstated reason cannot be audited, and the row is immutable once written.";
        }

        return rationale.Length > MaximumRationaleLength
            ? $"An assessment's rationale may be at most {MaximumRationaleLength} characters."
            : null;
    }

    private async Task<string?> SymbolAsync(Guid opportunityId, CancellationToken cancellationToken) =>
        await _db.Opportunities
            .AsNoTracking()
            .Where(opportunity => opportunity.OpportunityId == opportunityId)
            .Select(opportunity => opportunity.Identity.Symbol)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

    /// <summary>
    /// The current set's identifier, when its version is the one the inputs were read from — or <c>null</c> when the set has been
    /// superseded in the meantime, which the caller answers by asking for the assessment to be run again.
    /// </summary>
    private async Task<(Guid AssumptionSetId, int Version)?> ActiveSetAsync(
        Guid opportunityId,
        int version,
        CancellationToken cancellationToken)
    {
        var current = await _db.ValuationAssumptionSets
            .AsNoTracking()
            .Where(set => set.OpportunityId == opportunityId && set.SupersededAt == null)
            .Select(set => new { set.AssumptionSetId, set.Version })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return current is null || current.Version != version
            ? null
            : (current.AssumptionSetId, current.Version);
    }

    /// <summary>
    /// PIQ 09 §5.4's arithmetic over one recorded row (<c>WAVE-4.6</c>, <c>WI-0250</c>): the margin authored in the set the row
    /// names, applied to the row's own composites, with the record's last close beside it.
    /// </summary>
    private async Task<ValuationMaximumPriceModel> MaximumPriceAsync(
        ValuationAssessment assessment,
        string symbol,
        CancellationToken cancellationToken)
    {
        // The set is read by identifier, without the supersede filter: a superseded set stays readable, and the margin that
        // belongs to a recorded value is the one that produced it (DEC-179, DEC-185 point 1).
        var margin = await _db.ValuationAssumptionSets
            .AsNoTracking()
            .Where(set => set.AssumptionSetId == assessment.AssumptionSetId)
            .Select(set => new { set.MarginOfSafety })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var (aggregates, _) = await _coverage
            .ReadAggregatesAsync(assessment.OpportunityId, symbol, cancellationToken)
            .ConfigureAwait(false);

        return ValuationMaximumPriceCalculator.Compute(new ValuationMaximumPriceInputs(
            assessment.WeightedValue,
            Composites(assessment),
            margin?.MarginOfSafety,
            assessment.AssumptionSetVersion,
            assessment.AssumptionSetFingerprint,
            aggregates.LastClose,
            aggregates.LastSession));
    }

    /// <summary>
    /// The discounted cash flow's nine-cell grid for the base case (<c>WAVE-4.7</c>, <c>WI-0290</c>): derived on read from the
    /// record and the set version the assessment names, because the recorded row keeps the method's value and not the cells
    /// that produced it. A read that cannot assemble the inputs says why rather than serving an empty grid.
    /// </summary>
    private async Task<ValuationSensitivityModel> SensitivityAsync(
        ValuationAssessment assessment,
        CancellationToken cancellationToken)
    {
        var read = await _methods
            .GetAsync(assessment.OpportunityId, assessment.AssumptionSetVersion, cancellationToken)
            .ConfigureAwait(false);

        if (read?.Inputs is not { } inputs)
        {
            return new ValuationSensitivityModel(
                ValuationScenarioKind.Base,
                [],
                0,
                null,
                null,
                null,
                "The grid could not be derived: the inputs the assessment named are not readable.",
                string.Empty,
                read?.Absence ?? "The inputs the assessment named are not readable.");
        }

        var discountedCashFlow = DiscountedCashFlowCalculator.Compute(inputs);

        var scenario = discountedCashFlow.Scenarios
            .FirstOrDefault(value => value.Kind == ValuationScenarioKind.Base) ?? discountedCashFlow.Scenarios.FirstOrDefault();

        if (scenario?.Sensitivity is not { } grid)
        {
            return new ValuationSensitivityModel(
                scenario?.Kind ?? ValuationScenarioKind.Base,
                [],
                0,
                null,
                null,
                null,
                "The grid could not be derived: the base case has no discounted cash flow to move.",
                inputs.Basis,
                scenario?.Absence ?? "The base case has no discounted cash flow value, so it has no grid.");
        }

        return new ValuationSensitivityModel(
            scenario.Kind,
            grid.Cells,
            grid.AssessableCells,
            grid.BasePerShareValue,
            grid.MinimumChangePercent,
            grid.MaximumChangePercent,
            $"{grid.Note} It is derived on read from the record and set version {assessment.AssumptionSetVersion}, because the " +
            "recorded assessment stores the method's value rather than the cells that produced it.",
            inputs.Basis,
            null);
    }

    private static IReadOnlyList<ValuationScenarioComposite> Composites(ValuationAssessment assessment)
    {
        var rows = new List<ValuationScenarioComposite>(3);

        if (assessment.BearComposite is { } bear)
        {
            rows.Add(new(ValuationScenarioKind.Bear, bear));
        }

        if (assessment.BaseComposite is { } baseCase)
        {
            rows.Add(new(ValuationScenarioKind.Base, baseCase));
        }

        if (assessment.BullComposite is { } bull)
        {
            rows.Add(new(ValuationScenarioKind.Bull, bull));
        }

        return rows;
    }

    private static decimal? CompositeOf(ValuationSpectrumModel spectrum, ValuationScenarioKind kind) =>
        spectrum.Scenarios.FirstOrDefault(scenario => scenario.Kind == kind)?.Composite;

    private static ValuationAssessmentModel Map(ValuationAssessment assessment) =>
        new(
            assessment.AssessmentId,
            assessment.OpportunityId,
            assessment.AssumptionSetId,
            assessment.AssumptionSetVersion,
            assessment.AssumptionSetFingerprint,
            assessment.IsAssessable,
            assessment.BearComposite,
            assessment.BaseComposite,
            assessment.BullComposite,
            assessment.WeightedValue,
            assessment.ScenarioCount,
            assessment.ProbabilityMass,
            assessment.Dispersion,
            assessment.RangeLow,
            assessment.RangeHigh,
            assessment.Disagreement,
            assessment.DisagreementPercent,
            assessment.BaseMethodCount,
            assessment.FloorPerShare,
            StoredSpectrum.Deserialize(assessment.SpectrumJson),
            assessment.EvidenceFingerprint,
            assessment.Rationale,
            assessment.Author,
            assessment.CalculatedAt);
}

/// <summary>
/// The stored shape of a spectrum's per-method detail (<c>WAVE-4.5</c>, <c>WI-0249</c>): one owner of the serialization, so the
/// write and the read cannot disagree about what a recorded scenario is.
/// </summary>
/// <remarks>
/// The document is the computed spectrum, stored rather than re-derived: reading it back must never need the record or the set
/// to still be what they were, because that is what makes the row reproducible. A document that cannot be parsed is served as
/// no detail rather than as a failed read — the row's own numbers remain the record.
/// </remarks>
internal static class StoredSpectrum
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    /// <summary>Serializes the scenarios for the stored column.</summary>
    /// <param name="scenarios">The computed scenarios.</param>
    /// <returns>The JSON document.</returns>
    public static string Serialize(IReadOnlyList<ValuationSpectrumScenario> scenarios) =>
        JsonSerializer.Serialize(scenarios, Options);

    /// <summary>Reads the stored column back, or an empty list when it cannot be read.</summary>
    /// <param name="json">The stored document.</param>
    /// <returns>The recorded scenarios.</returns>
    public static IReadOnlyList<ValuationSpectrumScenario> Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<ValuationSpectrumScenario[]>(json, Options) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}
