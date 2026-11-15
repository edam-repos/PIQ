namespace PIQ.Domain.Content;

/// <summary>
/// Outcome of <c>PurgeAsync</c>: what a removal actually took away, and what the back-end could not remove.
/// <para>
/// The numbers are deliberately separate: payloads and metadata live in two seams, and the provider contract
/// exposes no item deletion (MS-SQL does, file system does not). Callers must not read "0 retained" as a
/// guarantee unless <see cref="BranchesRetained"/> is 0.
/// </para>
/// </summary>
/// <param name="PayloadsDeleted">Artifact byte streams removed from the content seam.</param>
/// <param name="MetadataDeleted">Data leaves removed from the metadata store.</param>
/// <param name="BranchesRetained">Category branches the back-end could not delete.</param>
public sealed record ContentArtifactPurgeResult(
    int PayloadsDeleted,
    int MetadataDeleted,
    int BranchesRetained)
{
    /// <summary>True when nothing is left behind — bytes, leaves and branches all gone.</summary>
    public bool IsComplete => BranchesRetained == 0;
}
