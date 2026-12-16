using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.Analytics;

/// <summary>One authored scenario as the API serves it (<c>WAVE-4.3</c>).</summary>
/// <param name="Kind">Which case it is: <c>Bear</c>, <c>Base</c> or <c>Bull</c>.</param>
/// <param name="Probability">Probability, in <c>(0, 1]</c>.</param>
/// <param name="GrowthRate">Growth rate the discounted cash flow projects.</param>
/// <param name="DiscountRate">Discount rate, strictly above the set's terminal growth rate.</param>
/// <param name="PeerMultiple">Peer multiple the multiples method applies.</param>
/// <param name="DividendGrowthRate">Dividend growth rate the dividend discount model compounds by.</param>
public sealed record ValuationAssumptionScenarioModel(
    string Kind,
    decimal Probability,
    decimal GrowthRate,
    decimal DiscountRate,
    decimal PeerMultiple,
    decimal DividendGrowthRate);

/// <summary>One authored peer reference as the API serves it (<c>WAVE-4.3</c>, <c>WI-0261</c>).</summary>
/// <param name="Symbol">The peer's symbol.</param>
/// <param name="Metric"><c>P/E</c> or <c>P/FFO</c>.</param>
/// <param name="Multiple">The multiple.</param>
/// <param name="Source">Where it was read from.</param>
/// <param name="AsOf">The date it describes.</param>
/// <param name="Caveat">The caveat the comparison needs, verbatim.</param>
public sealed record ValuationAssumptionPeerModel(
    string Symbol,
    string Metric,
    decimal Multiple,
    string Source,
    DateTime AsOf,
    string? Caveat);

/// <summary>
/// One version of the analyst's authored parameters (<c>WAVE-4.3</c>, <c>WI-0243</c>): the set, its scenarios and its peer
/// references, with the version number and the content fingerprint that make it attributable.
/// </summary>
/// <param name="OpportunityId">The opportunity the set belongs to.</param>
/// <param name="Version">Version ordinal, starting at 1.</param>
/// <param name="Fingerprint">Digest of the authored content.</param>
/// <param name="Author">Principal that authored the version.</param>
/// <param name="AuthoredAt">Instant it was authored.</param>
/// <param name="Reason">Why it exists.</param>
/// <param name="HorizonYears">Projection horizon in years.</param>
/// <param name="TerminalGrowthRate">Terminal growth rate.</param>
/// <param name="MarginOfSafety">Margin of safety.</param>
/// <param name="PreferredEquity">Authored preferred equity.</param>
/// <param name="Intangibles">Authored intangibles.</param>
/// <param name="PeerMultipleWeight">Weight of the peer-multiples method.</param>
/// <param name="DiscountedCashFlowWeight">Weight of the discounted-cash-flow method.</param>
/// <param name="DividendDiscountWeight">Weight of the dividend-discount method.</param>
/// <param name="Scenarios">The three scenarios.</param>
/// <param name="Peers">The authored peer references.</param>
/// <param name="IsPlatformDefault">Whether the set is a provisional default the pass recorded (<c>DEC-198</c>).</param>
public sealed record ValuationAssumptionSetModel(
    Guid OpportunityId,
    int Version,
    string Fingerprint,
    string Author,
    DateTimeOffset AuthoredAt,
    string Reason,
    int HorizonYears,
    decimal TerminalGrowthRate,
    decimal MarginOfSafety,
    decimal PreferredEquity,
    decimal Intangibles,
    decimal PeerMultipleWeight,
    decimal DiscountedCashFlowWeight,
    decimal DividendDiscountWeight,
    IReadOnlyList<ValuationAssumptionScenarioModel> Scenarios,
    IReadOnlyList<ValuationAssumptionPeerModel> Peers,
    bool IsPlatformDefault);

/// <summary>One version as the history serves it (<c>WAVE-4.3</c>, <c>WI-0244</c>).</summary>
/// <param name="Version">Version ordinal.</param>
/// <param name="Author">Principal that authored it.</param>
/// <param name="AuthoredAt">Instant it was authored.</param>
/// <param name="Reason">Why it exists.</param>
/// <param name="SupersededAt">Instant it stopped being current, or <c>null</c> while it is current.</param>
/// <param name="SupersededBy">Principal that replaced it, or <c>null</c> while it is current.</param>
/// <param name="Fingerprint">Digest of its content.</param>
/// <param name="IsCurrent">Whether this is the current version.</param>
/// <param name="IsPlatformDefault">Whether this version is a provisional default the pass recorded.</param>
public sealed record ValuationAssumptionVersionModel(
    int Version,
    string Author,
    DateTimeOffset AuthoredAt,
    string Reason,
    DateTimeOffset? SupersededAt,
    string? SupersededBy,
    string Fingerprint,
    bool IsCurrent,
    bool IsPlatformDefault);

/// <summary>
/// The assumption read of one opportunity (<c>WAVE-4.3</c>, <c>WI-0244</c>): the current set, every version's audit line,
/// and — when nothing is recorded — the absence named rather than an empty answer.
/// </summary>
/// <param name="OpportunityId">The opportunity read.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Active">The current set, or <c>null</c> when none is recorded.</param>
/// <param name="Versions">Every version's audit line, oldest first.</param>
/// <param name="Absence">Why there is no current set, or <c>null</c> when there is one.</param>
/// <param name="Note">What this read is, and what it is not.</param>
public sealed record ValuationAssumptionsModel(
    Guid OpportunityId,
    string Symbol,
    ValuationAssumptionSetModel? Active,
    IReadOnlyList<ValuationAssumptionVersionModel> Versions,
    string? Absence,
    string Note);

/// <summary>The answer to one authoring attempt: the new version, or the status and refusals a caller is answered with.</summary>
/// <param name="StatusCode">The status the route answers with.</param>
/// <param name="Set">The version after a successful authoring.</param>
/// <param name="Refusals">Every part of the submission that was refused, with its parameter.</param>
/// <param name="Problem">The one sentence that names the first refusal, when there is one.</param>
public sealed record ValuationAssumptionResult(
    int StatusCode,
    ValuationAssumptionSetModel? Set,
    IReadOnlyList<ValuationAssumptionRefusal> Refusals,
    string? Problem);

/// <summary>
/// The analyst's authored valuation parameters (<c>WAVE-4.3</c>, <c>WI-0243</c>, <c>DEC-179</c>): the read of the current set
/// and its history, and the one write that authors a new version.
/// </summary>
public interface IValuationAssumptionService
{
    /// <summary>Reads the current set, every version's audit line, or the named absence.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="version">
    /// The version to serve as <see cref="ValuationAssumptionsModel.Active"/> — an earlier version stays readable after it is
    /// superseded — or <c>null</c> for the current one.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The read, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<ValuationAssumptionsModel?> GetAsync(
        Guid opportunityId,
        int? version = null,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the current set, or <c>null</c> when none is recorded or the opportunity is unknown.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The current set, with its scenarios and peer references.</returns>
    Task<ValuationAssumptionSetModel?> GetActiveAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Author the next version: validates the submission, supersedes the current version and records a new one.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="draft">The submitted parameters, including the reason for the version.</param>
    /// <param name="author">Principal authoring the version.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new version, or the refusals it was answered with.</returns>
    /// <param name="isPlatformDefault">
    /// Whether the version is a provisional default the valuation pass recorded (<c>DEC-198</c>); an analyst's version is
    /// <c>false</c>.
    /// </param>
    Task<ValuationAssumptionResult> AuthorAsync(
        Guid opportunityId,
        ValuationAssumptionDraft? draft,
        string author,
        CancellationToken cancellationToken = default,
        bool isPlatformDefault = false);
}

/// <summary>
/// Records the analyst's own numbers and never invents one (<c>WAVE-4.3</c>). There is no route that computes a value here and no
/// path that edits a recorded version: a replacement writes the next version and supersedes the current one, so every number a
/// later assessment reports can be traced to the set it came from. Since <c>DEC-198</c> the valuation pass may record one
/// exception — a <b>provisional default</b> made of the form's starting values, marked <c>IsPlatformDefault</c> and superseded like
/// any other version once an analyst states their own set.
/// </summary>
public sealed class ValuationAssumptionService : IValuationAssumptionService
{
    /// <summary>What the read is, stated once so no caller paraphrases it.</summary>
    public const string ReadNote =
        "These parameters are the analyst's, not the platform's: every rate, multiple, probability, margin and weight here " +
        "was stated by the author named with the version, and a replacement supersedes a version rather than editing it. " +
        "The one exception is a version marked IsPlatformDefault: the valuation pass recorded the form's starting values because " +
        "no analyst set existed, and the analyst's own set supersedes it like any other version. A valuation computed from a set " +
        "names the version it used.";

    /// <summary>What the read says when no set is recorded.</summary>
    public const string AbsenceNote =
        "No assumption set is recorded for this opportunity. The valuation pass may record a provisional default from the form's " +
        "starting values and marks it as such; the platform otherwise states no growth rate, a discount rate, a terminal growth " +
        "rate, a peer multiple, a probability or a margin of its own. The methods that read them stay absent until a set exists.";

    private readonly SqlServerDbContext _db;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="db">System of record.</param>
    /// <param name="timeProvider">Clock for the audit instants.</param>
    public ValuationAssumptionService(SqlServerDbContext db, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _db = db;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<ValuationAssumptionsModel?> GetAsync(
        Guid opportunityId,
        int? version = null,
        CancellationToken cancellationToken = default)
    {
        var symbol = await SymbolAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (symbol is null)
        {
            return null;
        }

        var versions = await _db.ValuationAssumptionSets
            .AsNoTracking()
            .Where(set => set.OpportunityId == opportunityId)
            .OrderBy(set => set.Version)
            .Select(set => new ValuationAssumptionVersionModel(
                set.Version,
                set.Author,
                set.AuthoredAt,
                set.Reason,
                set.SupersededAt,
                set.SupersededBy,
                set.Fingerprint,
                set.SupersededAt == null,
                set.IsPlatformDefault))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var addressed = version is null
            ? await _db.ValuationAssumptionSets
                .AsNoTracking()
                .Include(set => set.Scenarios)
                .Include(set => set.Peers)
                .Where(set => set.OpportunityId == opportunityId && set.SupersededAt == null)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false)
            : await _db.ValuationAssumptionSets
                .AsNoTracking()
                .Include(set => set.Scenarios)
                .Include(set => set.Peers)
                .Where(set => set.OpportunityId == opportunityId && set.Version == version)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

        return new ValuationAssumptionsModel(
            opportunityId,
            symbol,
            addressed is null ? null : Map(addressed),
            versions,
            addressed is null ? Absence(version, versions) : null,
            ReadNote);
    }

    /// <inheritdoc />
    public async Task<ValuationAssumptionSetModel?> GetActiveAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var active = await _db.ValuationAssumptionSets
            .AsNoTracking()
            .Include(set => set.Scenarios)
            .Include(set => set.Peers)
            .Where(set => set.OpportunityId == opportunityId && set.SupersededAt == null)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return active is null ? null : Map(active);
    }

    /// <inheritdoc />
    public async Task<ValuationAssumptionResult> AuthorAsync(
        Guid opportunityId,
        ValuationAssumptionDraft? draft,
        string author,
        CancellationToken cancellationToken = default,
        bool isPlatformDefault = false)
    {
        if (await SymbolAsync(opportunityId, cancellationToken).ConfigureAwait(false) is null)
        {
            return new(
                404,
                null,
                [],
                $"No opportunity is recorded with identifier '{opportunityId}'.");
        }

        var validation = ValuationAssumptionRules.Validate(draft);

        if (!validation.IsAccepted)
        {
            return new(400, null, validation.Refusals, validation.Problem);
        }

        var values = validation.Values!;
        var now = _timeProvider.GetUtcNow();

        var current = await _db.ValuationAssumptionSets
            .Where(set => set.OpportunityId == opportunityId && set.SupersededAt == null)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var nextVersion = (await _db.ValuationAssumptionSets
                .AsNoTracking()
                .Where(set => set.OpportunityId == opportunityId)
                .MaxAsync(set => (int?)set.Version, cancellationToken)
                .ConfigureAwait(false) ?? 0) + 1;

        if (current is not null)
        {
            // Supersede, never edit: the previous version keeps every number it was authored with, and gains only the
            // record of when it stopped being current and who replaced it.
            current.SupersededAt = now;
            current.SupersededBy = author;
        }

        var set = new ValuationAssumptionSet
        {
            AssumptionSetId = Guid.NewGuid(),
            OpportunityId = opportunityId,
            Version = nextVersion,
            Author = author,
            AuthoredAt = now,
            Reason = draft!.Reason!.Trim(),
            IsPlatformDefault = isPlatformDefault,
            HorizonYears = values.HorizonYears,
            TerminalGrowthRate = values.TerminalGrowthRate,
            MarginOfSafety = values.MarginOfSafety,
            PreferredEquity = values.PreferredEquity,
            Intangibles = values.Intangibles,
            PeerMultipleWeight = values.PeerMultipleWeight,
            DiscountedCashFlowWeight = values.DiscountedCashFlowWeight,
            DividendDiscountWeight = values.DividendDiscountWeight,
            Fingerprint = values.Fingerprint,
        };

        foreach (var scenario in values.Scenarios)
        {
            set.Scenarios.Add(new ValuationScenario
            {
                ValuationScenarioId = Guid.NewGuid(),
                AssumptionSetId = set.AssumptionSetId,
                Kind = scenario.Kind,
                Probability = scenario.Probability,
                GrowthRate = scenario.GrowthRate,
                DiscountRate = scenario.DiscountRate,
                PeerMultiple = scenario.PeerMultiple,
                DividendGrowthRate = scenario.DividendGrowthRate,
            });
        }

        foreach (var peer in values.Peers)
        {
            set.Peers.Add(new ValuationPeerReference
            {
                PeerReferenceId = Guid.NewGuid(),
                AssumptionSetId = set.AssumptionSetId,
                Symbol = peer.Symbol,
                Metric = peer.Metric,
                Multiple = peer.Multiple,
                Source = peer.Source,
                AsOf = peer.AsOf,
                Caveat = peer.Caveat,
            });
        }

        _db.ValuationAssumptionSets.Add(set);

        try
        {
            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException)
        {
            // Two authors racing for the same version ordinal, or for the one current row: the indexes refuse the second
            // write, and the caller is told to re-read rather than being handed a silent overwrite.
            return new(
                409,
                null,
                [],
                "Another version of this opportunity's assumption set was recorded at the same moment. Re-read the set and author again.");
        }

        return new(201, Map(set), [], null);
    }

    private static string Absence(int? version, IReadOnlyList<ValuationAssumptionVersionModel> versions)
    {
        if (version is null)
        {
            return AbsenceNote;
        }

        var recorded = versions.Count == 0
            ? "No version is recorded for this opportunity."
            : $"The recorded versions are {string.Join(", ", versions.Select(row => row.Version))}.";

        return $"No version {version} is recorded for this opportunity. {recorded}";
    }

    private async Task<string?> SymbolAsync(Guid opportunityId, CancellationToken cancellationToken) =>
        await _db.Opportunities
            .AsNoTracking()
            .Where(opportunity => opportunity.OpportunityId == opportunityId)
            .Select(opportunity => opportunity.Identity.Symbol)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

    private static ValuationAssumptionSetModel Map(ValuationAssumptionSet set) =>
        new(
            set.OpportunityId,
            set.Version,
            set.Fingerprint,
            set.Author,
            set.AuthoredAt,
            set.Reason,
            set.HorizonYears,
            set.TerminalGrowthRate,
            set.MarginOfSafety,
            set.PreferredEquity,
            set.Intangibles,
            set.PeerMultipleWeight,
            set.DiscountedCashFlowWeight,
            set.DividendDiscountWeight,
            set.Scenarios
                .OrderBy(scenario => scenario.Kind)
                .Select(scenario => new ValuationAssumptionScenarioModel(
                    scenario.Kind.ToString(),
                    scenario.Probability,
                    scenario.GrowthRate,
                    scenario.DiscountRate,
                    scenario.PeerMultiple,
                    scenario.DividendGrowthRate))
                .ToArray(),
            set.Peers
                .OrderBy(peer => peer.Symbol, StringComparer.Ordinal)
                .ThenBy(peer => peer.Metric, StringComparer.Ordinal)
                .Select(peer => new ValuationAssumptionPeerModel(
                    peer.Symbol,
                    peer.Metric,
                    peer.Multiple,
                    peer.Source,
                    peer.AsOf,
                    peer.Caveat))
                .ToArray(),
            set.IsPlatformDefault);
}
