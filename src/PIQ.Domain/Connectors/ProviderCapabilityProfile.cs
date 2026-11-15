namespace PIQ.Domain.Connectors;

/// <summary>
/// What a provider can deliver, what it cannot, and what it costs — declared once per provider and
/// category (PIQ 07 §3). Every connector publishes one; the router selects on capability, never on
/// vendor, so downstream analytics never learn which provider supplied a fact.
/// </summary>
public sealed class ProviderCapabilityProfile
{
    /// <summary>Stable provider identifier recorded in provenance, for example <c>yahoo</c>.</summary>
    public required string ProviderId { get; init; }

    /// <summary>Human-readable provider name for diagnostics and the administration surface.</summary>
    public required string DisplayName { get; init; }

    /// <summary>Categories this profile serves. Usually one; a provider may declare several.</summary>
    public required IReadOnlyList<DataCategory> Categories { get; init; }

    /// <summary>Collection mode (active, passive, on-demand).</summary>
    public required ProviderMode Mode { get; init; }

    /// <summary>Capabilities the provider actually delivers for this category.</summary>
    public required ProviderCapability Capabilities { get; init; }

    /// <summary>Freshness of the delivered observations.</summary>
    public required ProviderFreshness Freshness { get; init; }

    /// <summary>Feed identifier recorded in provenance, for example <c>chart-v8-eod</c>.</summary>
    public required string Feed { get; init; }

    /// <summary>
    /// Version of the provider's terms under which the data was collected. Stored with every fact so a
    /// reviewer can tell which licence governed a historical observation.
    /// </summary>
    public required string TermsVersion { get; init; }

    /// <summary>Declared quota used by the router and by the connector's limiter.</summary>
    public ProviderQuota Quota { get; init; } = ProviderQuota.Unlimited;

    /// <summary>Commercial basis of the feed.</summary>
    public ProviderEntitlement Entitlement { get; init; } = ProviderEntitlement.Free;

    /// <summary>Datasets the provider exposes for this category (for example <c>eod-bars</c>, <c>quote</c>).</summary>
    public IReadOnlyList<string> Datasets { get; init; } = [];

    /// <summary>Returns whether the provider declares every capability in <paramref name="required"/>.</summary>
    /// <param name="required">Capabilities the caller needs.</param>
    /// <returns><c>true</c> when all requested capability bits are declared.</returns>
    public bool Supports(ProviderCapability required) => (Capabilities & required) == required;

    /// <summary>Returns whether the provider serves a category.</summary>
    /// <param name="category">Category the caller needs.</param>
    /// <returns><c>true</c> when the category is declared.</returns>
    public bool Serves(DataCategory category) => Categories.Contains(category);

    /// <summary>Returns whether this profile declares the dataset name.</summary>
    /// <param name="dataset">Dataset name, compared case-insensitively.</param>
    /// <returns><c>true</c> when the dataset is declared.</returns>
    public bool ProvidesDataset(string dataset) =>
        !string.IsNullOrWhiteSpace(dataset) &&
        Datasets.Contains(dataset, StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates the provenance record a payload from this provider must carry.</summary>
    /// <param name="retrievedAt">Instant the provider was called.</param>
    /// <param name="jobId">Scheduler job that performed the call, when applicable.</param>
    /// <param name="sourceUri">Exact provider URI, for re-fetching and audit.</param>
    /// <returns>Provenance stamped onto every canonical fact derived from the payload.</returns>
    public ProviderProvenance CreateProvenance(
        DateTimeOffset retrievedAt,
        string? jobId = null,
        string? sourceUri = null) =>
        new(ProviderId, Feed, TermsVersion, retrievedAt, jobId, sourceUri);
}

/// <summary>
/// Whether a registered connector can actually run, and why not when it cannot. Startup reports this so a
/// missing key degrades one capability explicitly instead of silently collecting nothing (PIQ 07 §6).
/// </summary>
/// <param name="ProviderId">Provider identifier.</param>
/// <param name="DisplayName">Human-readable provider name.</param>
/// <param name="Categories">Categories the connector serves.</param>
/// <param name="IsConfigured">Whether the connector has the configuration it needs.</param>
/// <param name="Feed">Feed the connector records in provenance.</param>
public sealed record ConnectorAvailability(
    string ProviderId,
    string DisplayName,
    IReadOnlyList<DataCategory> Categories,
    bool IsConfigured,
    string Feed);

/// <summary>
/// Where a fact came from and when it was retrieved. Provenance is how a reviewer answers "where did
/// this number come from" (PIQ 07 §5.5), so it is carried on every canonical write rather than kept as
/// side metadata.
/// </summary>
/// <param name="ProviderId">Provider that supplied the payload.</param>
/// <param name="Feed">Feed or endpoint within the provider.</param>
/// <param name="TermsVersion">Terms version under which the data was collected.</param>
/// <param name="RetrievedAt">Instant the payload was retrieved.</param>
/// <param name="JobId">Scheduler job identifier, when the collection was scheduled.</param>
/// <param name="SourceUri">Exact source URI, when the provider exposes a stable one.</param>
public sealed record ProviderProvenance(
    string ProviderId,
    string Feed,
    string TermsVersion,
    DateTimeOffset RetrievedAt,
    string? JobId = null,
    string? SourceUri = null);
