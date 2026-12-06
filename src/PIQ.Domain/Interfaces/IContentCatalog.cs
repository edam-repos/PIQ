using PIQ.Domain.Content;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Contract for the unstructured content catalog (PIQ 02, backed by <c>Edam.Data.Catalog</c>). Filings,
/// transcripts and research reports are addressed by <b>opportunity + category + file name</b>, never by a
/// physical location, so the storage back-end (file system today, database or blob later) stays a
/// configuration detail.
/// </summary>
public interface IContentCatalog
{
    /// <summary>
    /// Stores (or replaces) an artifact and returns its catalogue metadata.
    /// </summary>
    /// <param name="upload">Artifact and payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Metadata of the stored artifact.</returns>
    Task<ContentArtifactInfo> StoreAsync(ContentArtifactUpload upload, CancellationToken cancellationToken = default);

    /// <summary>Reads catalogue metadata for an artifact, or <c>null</c> when it is not catalogued.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="category">Artifact class.</param>
    /// <param name="fileName">File name within the category.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The metadata, or <c>null</c>.</returns>
    Task<ContentArtifactInfo?> GetInfoAsync(
        Guid opportunityId,
        ContentArtifactCategory category,
        string fileName,
        CancellationToken cancellationToken = default);

    /// <summary>Opens the artifact bytes, or returns <c>null</c> when absent.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="category">Artifact class.</param>
    /// <param name="fileName">File name within the category.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A readable stream owned by the caller, or <c>null</c>.</returns>
    Task<Stream?> OpenReadAsync(
        Guid opportunityId,
        ContentArtifactCategory category,
        string fileName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists every artifact recorded for one opportunity (<c>WAVE-3.40</c>, <c>WI-0220</c>, <c>DEC-164</c>): the catalog already stores
    /// the metadata as the leaf value, so a viewer can enumerate what exists instead of guessing file names.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The artifacts, newest first; empty when none were recorded.</returns>
    Task<IReadOnlyList<ContentArtifactInfo>> ListAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);
    /// <summary>Reports whether the artifact payload exists.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="category">Artifact class.</param>
    /// <param name="fileName">File name within the category.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> when the payload exists.</returns>
    Task<bool> ExistsAsync(
        Guid opportunityId,
        ContentArtifactCategory category,
        string fileName,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the artifact payload and its catalogue metadata.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="category">Artifact class.</param>
    /// <param name="fileName">File name within the category.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> when something was removed.</returns>
    Task<bool> DeleteAsync(
        Guid opportunityId,
        ContentArtifactCategory category,
        string fileName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes every artifact of an opportunity — the deletion path a document-retention or erasure request needs.
    /// Payloads and metadata leaves are always removed; the category branches themselves are removed only when the
    /// back-end exposes item deletion, which the result reports.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What was removed, and what the back-end retained.</returns>
    Task<ContentArtifactPurgeResult> PurgeAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);
}
