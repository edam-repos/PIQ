using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace PIQ.Application.Analytics;

/// <summary>One applied weight version as a read serves it (<c>WAVE-6.3</c>, <c>WI-0323</c>).</summary>
/// <param name="Version">Version identifier.</param>
/// <param name="Label">How the set describes itself.</param>
/// <param name="AppliedAtUtc">When it was applied.</param>
/// <param name="AppliedBy">Principal that applied it.</param>
/// <param name="Source">Calibration proposal fingerprint or <c>manual</c>.</param>
/// <param name="Note">Why the change was made.</param>
public sealed record ScoringWeightVersionModel(
    string Version,
    string Label,
    DateTimeOffset AppliedAtUtc,
    string AppliedBy,
    string Source,
    string Note);

/// <summary>
/// The weight contract the platform scores under (<c>WAVE-6.3</c>, <c>WI-0323</c>): the applied set, or the baseline with the reason it
/// is used, beside every version that was ever applied.
/// </summary>
/// <param name="IsApplied">Whether an applied set exists; <c>false</c> means the baseline scores.</param>
/// <param name="Active">The set the metrics use.</param>
/// <param name="Versions">Every applied version, newest first.</param>
/// <param name="Note">What the read is, and what it is not.</param>
public sealed record ScoringWeightRead(
    bool IsApplied,
    MoifWeightSet Active,
    IReadOnlyList<ScoringWeightVersionModel> Versions,
    string Note);

/// <summary>An operator's request to apply a weight contract (<c>WI-0323</c>).</summary>
/// <param name="Weights">Seven weights in dimension order; a set that does not sum to one is refused.</param>
/// <param name="Label">How the set describes itself; a default is derived when absent.</param>
/// <param name="Source">What proposed it, such as a calibration proposal fingerprint, or <c>manual</c>.</param>
/// <param name="Note">Why the change was made.</param>
public sealed record ScoringWeightApplyRequest(
    IReadOnlyList<decimal> Weights,
    string? Label,
    string? Source,
    string? Note);

/// <summary>The answer to an apply (<c>WI-0323</c>).</summary>
/// <param name="StatusCode">The status the route answers with.</param>
/// <param name="Read">The weight read after a successful apply.</param>
/// <param name="Problem">Why nothing was applied.</param>
public sealed record ScoringWeightApplyResult(int StatusCode, ScoringWeightRead? Read, string? Problem);

/// <summary>Reads and applies the MOIF weight contract (<c>WAVE-6.3</c>, <c>WI-0323</c>).</summary>
public interface IScoringWeightService
{
    /// <summary>Reads the active set and the applied versions.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The read; the baseline with its reason when nothing was applied.</returns>
    Task<ScoringWeightRead> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Applies a new weight version after validation.</summary>
    /// <param name="request">Weights, label, source and note.</param>
    /// <param name="appliedBy">Principal applying it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The read after the apply, or the status and sentence that refused it.</returns>
    Task<ScoringWeightApplyResult> ApplyAsync(
        ScoringWeightApplyRequest request,
        string appliedBy,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The applied-weight record (<c>WAVE-6.3</c>, <c>WI-0323</c>): the newest applied set is the contract the metrics score under, and a
/// new one is applied by a reviewed operator action rather than a code change.
/// </summary>
public sealed class ScoringWeightService : IScoringWeightService
{
    /// <summary>Source value for an apply the operator made by hand rather than from a proposal.</summary>
    public const string ManualSource = "manual";

    private readonly SqlServerDbContext _db;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="db">System of record, where the applied sets live.</param>
    /// <param name="timeProvider">Clock the applied instant is measured by.</param>
    public ScoringWeightService(SqlServerDbContext db, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _db = db;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<ScoringWeightRead> GetAsync(CancellationToken cancellationToken = default)
    {
        var versions = await _db.ScoringWeightProfiles
            .AsNoTracking()
            .OrderByDescending(profile => profile.AppliedAtUtc)
            .ThenByDescending(profile => profile.Version)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (versions.Count == 0)
        {
            return new(
                false,
                MoifWeightSet.Baseline,
                [],
                "No weight contract has been applied, so the platform scores under the shipped baseline (MOIF-W1). An applied set is a reviewed decision recorded here, and the newest one is what every score names.");
        }

        var active = ToSet(versions[0]);

        return new(
            true,
            active,
            versions.Select(profile => ToModel(profile)).ToArray(),
            $"The metrics score under {active.Version}, applied {versions[0].AppliedAtUtc:yyyy-MM-dd HH:mm} UTC by {versions[0].AppliedBy} from {versions[0].Source}. {versions.Count} version(s) are on record; the newest is active, and an earlier one stays reproducible.");
    }

    /// <inheritdoc />
    public async Task<ScoringWeightApplyResult> ApplyAsync(
        ScoringWeightApplyRequest request,
        string appliedBy,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var versions = await _db.ScoringWeightProfiles
            .OrderByDescending(profile => profile.AppliedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var activeVersion = versions.Count == 0 ? MoifWeightSet.Baseline.Version : versions[0].Version;
        var version = MoifWeightSet.NextVersion(activeVersion);
        var label = string.IsNullOrWhiteSpace(request.Label)
            ? $"PIQ applied weights {version}"
            : request.Label.Trim();

        MoifWeightSet set;

        try
        {
            set = MoifWeightSet.Create(version, label, request.Weights);
        }
        catch (ArgumentException exception)
        {
            return new(400, null, exception.Message);
        }

        if (versions.Exists(profile => string.Equals(profile.Version, set.Version, StringComparison.OrdinalIgnoreCase)))
        {
            return new(409, null, $"Weight version '{set.Version}' is already applied; apply a set under a version that is not on record.");
        }

        var profile = new ScoringWeightProfile
        {
            ProfileId = Guid.NewGuid(),
            Version = set.Version,
            Label = set.Label,
            MarketStructureWeight = set.MarketStructureWeight,
            SecurityStrengthWeight = set.SecurityStrengthWeight,
            TechnicalConfirmationWeight = set.TechnicalConfirmationWeight,
            ContractQualityWeight = set.ContractQualityWeight,
            RiskRewardWeight = set.RiskRewardWeight,
            HistoricalAnalogueWeight = set.HistoricalAnalogueWeight,
            ThesisIntegrityWeight = set.ThesisIntegrityWeight,
            Source = string.IsNullOrWhiteSpace(request.Source) ? ManualSource : request.Source.Trim(),
            AppliedBy = appliedBy,
            AppliedAtUtc = _timeProvider.GetUtcNow(),
            Note = request.Note?.Trim() ?? string.Empty,
        };

        _db.ScoringWeightProfiles.Add(profile);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new(200, await GetAsync(cancellationToken).ConfigureAwait(false), null);
    }

    private static MoifWeightSet ToSet(ScoringWeightProfile profile) =>
        MoifWeightSet.Create(
            profile.Version,
            profile.Label,
            [
                profile.MarketStructureWeight,
                profile.SecurityStrengthWeight,
                profile.TechnicalConfirmationWeight,
                profile.ContractQualityWeight,
                profile.RiskRewardWeight,
                profile.HistoricalAnalogueWeight,
                profile.ThesisIntegrityWeight,
            ]);

    private static ScoringWeightVersionModel ToModel(ScoringWeightProfile profile) =>
        new(profile.Version, profile.Label, profile.AppliedAtUtc, profile.AppliedBy, profile.Source, profile.Note);
}
