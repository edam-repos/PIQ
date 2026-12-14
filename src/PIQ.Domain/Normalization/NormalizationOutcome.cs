using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PIQ.Domain.Connectors;
using PIQ.Domain.Content;
using PIQ.Domain.Models;
using PIQ.Domain.Search;

namespace PIQ.Domain.Normalization;

/// <summary>
/// The canonical result of reading one provider payload: the entities derived from it, the searchable
/// projection of its text, the raw artifact to catalogue, and any facts the reader had to skip.
/// </summary>
public sealed class NormalizationOutcome
{
    /// <summary>Provenance carried onto every entity, search document and catalog artifact.</summary>
    public required ProviderProvenance Provenance { get; init; }

    /// <summary>Category of the payload that produced this outcome.</summary>
    public required DataCategory Category { get; init; }

    /// <summary>Dataset name within the provider.</summary>
    public required string Dataset { get; init; }

    /// <summary>Symbol the outcome describes, when the category is security-scoped.</summary>
    public string? Symbol { get; init; }

    /// <summary>Security identity, when the payload carries classification fields.</summary>
    public SecurityIdentity? Identity { get; init; }

    /// <summary>Market snapshot, when the payload carries quote fields.</summary>
    public MarketStatistics? MarketStatistics { get; init; }

    /// <summary>Daily bars, keyed by trading date.</summary>
    public IReadOnlyList<TradeBar> TradeBars { get; init; } = [];

    /// <summary>Listed option contracts, when the payload carries a chain (<c>WAVE-5.2</c>, <c>WI-0301</c>).</summary>
    public IReadOnlyList<OptionContract> OptionContracts { get; init; } = [];

    /// <summary>Statement periods, keyed by period end.</summary>
    public IReadOnlyList<FinancialPeriod> FinancialPeriods { get; init; } = [];

    /// <summary>Segment breakdown rows.</summary>
    public IReadOnlyList<SegmentPerformance> SegmentPerformances { get; init; } = [];

    /// <summary>News intelligence items.</summary>
    public IReadOnlyList<NewsItem> News { get; init; } = [];

    /// <summary>Company-level events.</summary>
    public IReadOnlyList<CorporateEvent> CorporateEvents { get; init; } = [];

    /// <summary>Industry and macroeconomic events.</summary>
    public IReadOnlyList<IndustryEvent> IndustryEvents { get; init; } = [];

    /// <summary>Searchable projection of the payload's text, ready for the PostgreSQL index.</summary>
    public IReadOnlyList<KnowledgeSearchDocument> SearchDocuments { get; init; } = [];

    /// <summary>Raw payload to store in the content catalog; <c>null</c> when the payload needs no artifact.</summary>
    public RawPayloadArtifact? RawPayload { get; init; }

    /// <summary>Facts the reader could not use, with the reason. Never silently dropped (PIQ 07 §6).</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>Number of canonical entities the outcome would write.</summary>
    public int CanonicalEntityCount =>
        (Identity is null ? 0 : 1) +
        (MarketStatistics is null ? 0 : 1) +
        TradeBars.Count +
        FinancialPeriods.Count +
        SegmentPerformances.Count +
        News.Count +
        CorporateEvents.Count +
        IndustryEvents.Count;

    /// <summary>True when the payload produced no canonical entity and no search document.</summary>
    public bool IsEmpty => CanonicalEntityCount == 0 && SearchDocuments.Count == 0;
}

/// <summary>
/// The raw provider payload on its way to the content catalog, so a canonical row can always be traced
/// back to the bytes it was derived from (PIQ 07 §5.3).
/// </summary>
/// <param name="Category">Artifact class within the catalog.</param>
/// <param name="FileName">Deterministic file name within the opportunity/category.</param>
/// <param name="ContentType">Media type of the payload.</param>
/// <param name="Content">Payload text.</param>
public sealed record RawPayloadArtifact(
    ContentArtifactCategory Category,
    string FileName,
    string ContentType,
    string Content);

/// <summary>
/// Deterministic surrogate keys for canonical facts: provider + natural key + effective date, plus a hash of
/// the fact's value. Re-delivering a window therefore writes nothing new, while a corrected value — same
/// natural key, different bytes — is recorded as a new ingestion event against the same canonical row,
/// which is what "a correction is a new version, not a duplicate" means in practice (PIQ 07 §5.2).
/// </summary>
public static class CanonicalFingerprint
{
    /// <summary>Builds a fingerprint from its parts.</summary>
    /// <param name="providerId">Provider that supplied the fact.</param>
    /// <param name="entityType">Canonical entity type, for example <c>TradeBar</c>.</param>
    /// <param name="naturalKey">The fact's natural key within that type.</param>
    /// <param name="effectiveDate">Date the fact is effective for (trading day, period end, publication day).</param>
    /// <param name="contentHash">Hash of the fact's value; when omitted the fingerprint identifies the slot only.</param>
    /// <returns>Lower-case SHA-256 hex digest, stable across processes and machines.</returns>
    public static string Create(
        string providerId,
        string entityType,
        string naturalKey,
        DateOnly effectiveDate,
        string? contentHash = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
        ArgumentException.ThrowIfNullOrWhiteSpace(naturalKey);

        var material = string.Join(
            '|',
            providerId.ToLowerInvariant(),
            entityType,
            naturalKey,
            effectiveDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            contentHash ?? "slot");

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(material)));
    }
}
