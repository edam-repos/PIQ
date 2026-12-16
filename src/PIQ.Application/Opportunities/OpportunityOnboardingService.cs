using System.Globalization;
using Microsoft.Extensions.Logging;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Opportunities;

/// <summary>How an onboarding request ended (<c>WAVE-3.19</c>, <c>DEC-144</c>).</summary>
public enum OnboardingOutcome
{
    /// <summary>The opportunity was created from the provider's identity payload.</summary>
    Created,

    /// <summary>The symbol is already tracked; the existing identifier is returned.</summary>
    AlreadyTracked,

    /// <summary>
    /// The symbol was archived and has been restored by this call (<c>WAVE-3.21</c>, <c>DEC-146</c>): the same
    /// opportunity comes back with its recorded history rather than a second identity.
    /// </summary>
    Restored,

    /// <summary>No market-data provider is configured on this host.</summary>
    NoProvider,

    /// <summary>The provider could not resolve the symbol, or the payload could not be ingested.</summary>
    ProviderRefused,

    /// <summary>
    /// The provider answered but the ticker could not be completed (the daily series was missing or unreadable); nothing was kept
    /// (<c>WAVE-6.20</c>, <c>WI-0347</c>). An error, not a warning: the first add is all-or-nothing.
    /// </summary>
    NotRecorded,
}

/// <summary>What one onboarding request did (<c>WAVE-3.19</c>, <c>DEC-144</c>).</summary>
/// <param name="Outcome">How it ended.</param>
/// <param name="OpportunityId">The tracked opportunity, when there is one.</param>
/// <param name="Symbol">The normalised symbol.</param>
/// <param name="BarsRecorded">Daily bars inserted from the best-effort read after creation.</param>
/// <param name="Note">The platform's reason when something was refused or a series was not read.</param>
public sealed record OpportunityOnboardingResult(
    OnboardingOutcome Outcome,
    Guid? OpportunityId,
    string Symbol,
    int BarsRecorded,
    string? Note);

/// <summary>
/// Turns a typed ticker into a tracked canonical opportunity (<c>WAVE-3.19</c>, <c>DEC-144</c>).
/// <para>
/// It does not write canonical rows itself: <see cref="IOpportunityRepository"/> is read-only by contract, and
/// <see cref="ICanonicalIngestionService"/> creates the opportunity when the request carries an empty identifier. This
/// service resolves the provider payload and hands it over, which keeps ingestion the single write path. A symbol that
/// already exists but is archived is restored through <see cref="IOpportunityLifecycleRepository"/> instead: the row was
/// kept, so "track it again" is a restore, not a second identity (<c>WAVE-3.21</c>, <c>DEC-146</c>).
/// </para>
/// </summary>
public interface IOpportunityOnboardingService
{
    /// <summary>Resolves a symbol through the configured provider and tracks it.</summary>
    /// <param name="symbol">Ticker the analyst typed; trimmed and upper-cased.</param>
    /// <param name="actor">Principal the provenance attributes the row to.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The outcome; never <c>null</c>.</returns>
    Task<OpportunityOnboardingResult> OnboardAsync(
        string symbol,
        string actor,
        CancellationToken cancellationToken = default);
}

/// <summary>Default onboarding service over the provider registry and the single ingestion path.</summary>
public sealed class OpportunityOnboardingService : IOpportunityOnboardingService
{
    private const int BarBackfillDays = 90;
    private const int MaximumSymbolLength = 16;

    private readonly IConnectorProviderRegistry _registry;
    private readonly ICanonicalIngestionService _ingestion;
    private readonly IOpportunityRepository _opportunities;
    private readonly IOpportunityLifecycleRepository _lifecycle;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OpportunityOnboardingService> _logger;

    /// <summary>Creates the service.</summary>
    /// <param name="registry">Capability router over the configured connectors.</param>
    /// <param name="ingestion">The single write path into the three sinks.</param>
    /// <param name="opportunities">Read side, used for the duplicate check.</param>
    /// <param name="lifecycle">Restore write, used when the symbol already exists and is archived.</param>
    /// <param name="timeProvider">Clock for the bar window and the provenance instant.</param>
    /// <param name="logger">Logger for the provider and ingestion failures.</param>
    public OpportunityOnboardingService(
        IConnectorProviderRegistry registry,
        ICanonicalIngestionService ingestion,
        IOpportunityRepository opportunities,
        IOpportunityLifecycleRepository lifecycle,
        TimeProvider timeProvider,
        ILogger<OpportunityOnboardingService> logger)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(ingestion);
        ArgumentNullException.ThrowIfNull(opportunities);
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _registry = registry;
        _ingestion = ingestion;
        _opportunities = opportunities;
        _lifecycle = lifecycle;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>Normalises a typed symbol: trimmed and upper-cased.</summary>
    /// <param name="symbol">The typed value.</param>
    /// <returns>The normalised symbol, or an empty string when there is nothing to track.</returns>
    public static string Normalise(string? symbol) => string.IsNullOrWhiteSpace(symbol)
        ? string.Empty
        : symbol.Trim().ToUpperInvariant();

    /// <summary>
    /// Whether a normalised symbol is plausible as a ticker: letters, digits and the punctuation exchanges use, bounded in
    /// length. The provider is the final authority; this only refuses what no provider could resolve.
    /// </summary>
    /// <param name="symbol">A normalised symbol.</param>
    /// <returns><c>true</c> when the shape is usable.</returns>
    public static bool IsPlausible(string symbol) =>
        !string.IsNullOrEmpty(symbol)
        && symbol.Length <= MaximumSymbolLength
        && symbol.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '^' or '=');

    /// <inheritdoc />
    public async Task<OpportunityOnboardingResult> OnboardAsync(
        string symbol,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var normalised = Normalise(symbol);

        var existing = await _opportunities.FindBySymbolAsync(normalised, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            // WAVE-3.21 (DEC-146): an archived ticker comes back with its recorded history. The row was never deleted, so
            // "add it again" is a restore of the same identity — never a second insert (the unique symbol index would
            // refuse one) and never a 409 without a way forward.
            if (existing.ArchivedAt is not null)
            {
                await _lifecycle.RestoreAsync(existing.OpportunityId, cancellationToken).ConfigureAwait(false);

                return new OpportunityOnboardingResult(
                    OnboardingOutcome.Restored,
                    existing.OpportunityId,
                    normalised,
                    0,
                    $"{normalised} was archived and is tracked again; its recorded history is unchanged.");
            }

            return new OpportunityOnboardingResult(
                OnboardingOutcome.AlreadyTracked,
                existing.OpportunityId,
                normalised,
                0,
                $"The platform already tracks {normalised}.");
        }

        var provider = _registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.Delayed)
                       ?? _registry.Resolve<IMarketDataProvider>(DataCategory.MarketData, ProviderCapability.RealTime);

        if (provider is null)
        {
            return new OpportunityOnboardingResult(
                OnboardingOutcome.NoProvider,
                null,
                normalised,
                0,
                "No market-data provider is configured on this host, so no identity can be resolved for the symbol.");
        }

        var lookup = new SecurityLookup(normalised);

        // The provenance row names who asked for the symbol: the ingestion job identifier is the platform's own audit
        // carrier, so onboarding needs no new table in this wave (DEC-144).
        var jobId = $"onboarding:{SanitiseActor(actor)}";

        // WAVE-6.20 (WI-0347): onboarding is all-or-nothing. Both provider answers are read before anything is written, and a
        // failure after the identity is written discards the new row, so a refused add never leaves a half-recorded ticker.
        ProviderResponse identityResponse;

        try
        {
            identityResponse = await provider.GetSecurityIdentityAsync(lookup, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Onboarding {Symbol} was refused by {Provider}", normalised, provider.Profile.ProviderId);

            return new OpportunityOnboardingResult(
                OnboardingOutcome.ProviderRefused,
                null,
                normalised,
                0,
                $"{provider.Profile.DisplayName} could not resolve {normalised}: {exception.Message}. " +
                "Nothing was recorded; no rollback was needed.");
        }

        ProviderResponse barsResponse;

        try
        {
            var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
            var from = today.AddDays(-BarBackfillDays);
            barsResponse = await provider
                .GetDailyBarsAsync(new TradeBarRequest(lookup, from, today), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The daily series for {Symbol} could not be read; nothing was recorded", normalised);

            return new OpportunityOnboardingResult(
                OnboardingOutcome.NotRecorded,
                null,
                normalised,
                0,
                $"{normalised} was not added: {provider.Profile.DisplayName} resolved it, but its daily series could not be read " +
                $"({exception.Message}). Nothing was recorded; no rollback was needed.");
        }

        IngestionResult identity;

        try
        {
            identity = await _ingestion
                .IngestAsync(new IngestionRequest(identityResponse, Guid.Empty, jobId), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            await DiscardAsync(normalised, null, CancellationToken.None).ConfigureAwait(false);
            throw;
        }
        catch (Exception exception)
        {
            var rollback = await DiscardAsync(normalised, null, cancellationToken).ConfigureAwait(false);
            _logger.LogError(exception, "Onboarding {Symbol} could not record the security profile; nothing was kept", normalised);

            return new OpportunityOnboardingResult(
                OnboardingOutcome.NotRecorded,
                null,
                normalised,
                0,
                $"{normalised} was not added: its security profile could not be recorded ({exception.Message}). " +
                $"Rolled back: {rollback}.");
        }

        if (identity.CanonicalRowsInserted == 0 && identity.CanonicalRowsUpdated == 0)
        {
            var rollback = await DiscardAsync(normalised, identity.OpportunityId, cancellationToken).ConfigureAwait(false);
            _logger.LogError("Onboarding {Symbol} read a profile but no security record could be written; nothing was kept", normalised);

            return new OpportunityOnboardingResult(
                OnboardingOutcome.NotRecorded,
                null,
                normalised,
                0,
                $"{normalised} was not added: {provider.Profile.DisplayName} answered, but no security record could be read " +
                $"from its answer. Rolled back: {rollback}.");
        }

        var bars = 0;

        try
        {
            var series = await _ingestion
                .IngestAsync(new IngestionRequest(barsResponse, identity.OpportunityId, jobId), cancellationToken)
                .ConfigureAwait(false);

            bars = series.CanonicalRowsInserted;
        }
        catch (OperationCanceledException)
        {
            await DiscardAsync(normalised, identity.OpportunityId, CancellationToken.None).ConfigureAwait(false);
            throw;
        }
        catch (Exception exception)
        {
            var rollback = await DiscardAsync(normalised, identity.OpportunityId, cancellationToken).ConfigureAwait(false);
            _logger.LogError(exception, "The daily series for {Symbol} could not be recorded; the ticker was not added", normalised);

            return new OpportunityOnboardingResult(
                OnboardingOutcome.NotRecorded,
                null,
                normalised,
                0,
                $"{normalised} was not added: {provider.Profile.DisplayName} resolved it, but its daily series could not be recorded " +
                $"({exception.Message}). Rolled back: {rollback}.");
        }

        if (bars == 0)
        {
            var rollback = await DiscardAsync(normalised, identity.OpportunityId, cancellationToken).ConfigureAwait(false);
            _logger.LogError("Onboarding {Symbol} recorded no daily session; the ticker was not kept", normalised);

            return new OpportunityOnboardingResult(
                OnboardingOutcome.NotRecorded,
                null,
                normalised,
                0,
                $"{normalised} was not added: {provider.Profile.DisplayName} resolved it, but no daily session came back for the " +
                $"last {BarBackfillDays} days. Rolled back: {rollback}.");
        }

        return new OpportunityOnboardingResult(
            OnboardingOutcome.Created,
            identity.OpportunityId,
            normalised,
            bars,
            string.Create(
                CultureInfo.InvariantCulture,
                $"{bars} recorded session{(bars == 1 ? string.Empty : "s")} were read."));
    }

    /// <summary>
    /// Removes the opportunity a failed first add created (<c>WAVE-6.20</c>, <c>WI-0347</c>) and returns the trace the refusal carries
    /// (<c>WAVE-6.21</c>, <c>WI-0348</c>): what was removed, or why the rollback could not run. Best effort: a cleanup failure is logged
    /// and the original refusal is still returned.
    /// </summary>
    private async Task<string> DiscardAsync(string symbol, Guid? opportunityId, CancellationToken cancellationToken)
    {
        try
        {
            var target = opportunityId is { } known && known != Guid.Empty
                ? known
                : (await _opportunities.FindBySymbolAsync(symbol, cancellationToken).ConfigureAwait(false))?.OpportunityId;

            if (target is not { } id || id == Guid.Empty)
            {
                return "nothing had been written, so there was nothing to roll back";
            }

            var rollback = await _ingestion.DiscardNewOpportunityAsync(id, cancellationToken).ConfigureAwait(false);

            if (rollback is null)
            {
                return "nothing had been written, so there was nothing to roll back";
            }

            var trace = $"the new opportunity {id} and its identity were removed; " +
                $"{rollback.SearchDocumentsRemoved} search document(s) and {rollback.ArtifactsRemoved} artifact(s) were removed";

            if (rollback.ArtifactBranchesRetained > 0)
            {
                trace += $"; {rollback.ArtifactBranchesRetained} catalog branch(es) were retained";
            }

            if (rollback.ArtifactProblem is not null)
            {
                trace += $"; the artifact purge failed ({rollback.ArtifactProblem})";
            }

            return trace + "; no ticker was kept";
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "The incomplete onboarding row for {Symbol} could not be discarded", symbol);
            return $"the rollback itself failed ({exception.Message}); an error was logged";
        }
    }

    private static string SanitiseActor(string actor) => string.IsNullOrWhiteSpace(actor)
        ? "unknown"
        : actor.Trim().Length <= 64
            ? actor.Trim()
            : actor.Trim()[..64];
}
