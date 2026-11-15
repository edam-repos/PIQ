namespace PIQ.Domain.Content;

/// <summary>
/// Metadata describing a stored artifact. The bytes themselves are only reachable through
/// <see cref="Interfaces.IContentCatalog.OpenReadAsync"/>; this record is what catalogue browsing shows.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity the artifact belongs to.</param>
/// <param name="Category">Artifact class.</param>
/// <param name="FileName">File name within the category.</param>
/// <param name="ContentType">Media type of the payload.</param>
/// <param name="SizeBytes">Payload size in bytes.</param>
/// <param name="Sha256">SHA-256 of the payload, for integrity checks and de-duplication.</param>
/// <param name="StoredAt">Instant the artifact was catalogued.</param>
/// <param name="CatalogPath">Container-relative catalog path (ADR-0011 addressing).</param>
/// <param name="ContainerId">Catalog container that owns the path.</param>
public sealed record ContentArtifactInfo(
    Guid OpportunityId,
    ContentArtifactCategory Category,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    DateTimeOffset StoredAt,
    string CatalogPath,
    string ContainerId);
