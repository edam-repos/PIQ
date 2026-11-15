namespace PIQ.Domain.Content;

/// <summary>
/// A binary or unstructured artifact being written to the content catalog. The catalog reads the stream from
/// its current position and never disposes it — ownership stays with the caller.
/// </summary>
public sealed class ContentArtifactUpload
{
    /// <summary>Canonical opportunity the artifact belongs to.</summary>
    public Guid OpportunityId { get; init; }

    /// <summary>Artifact class.</summary>
    public ContentArtifactCategory Category { get; init; }

    /// <summary>File name within the category, for example <c>10-K-2026.pdf</c>.</summary>
    public string FileName { get; init; } = string.Empty;

    /// <summary>Media type of the payload, for example <c>application/pdf</c>.</summary>
    public string ContentType { get; init; } = "application/octet-stream";

    /// <summary>Payload bytes.</summary>
    public Stream Content { get; init; } = Stream.Null;
}
