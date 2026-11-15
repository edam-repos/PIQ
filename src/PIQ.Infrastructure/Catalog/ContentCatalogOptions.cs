namespace PIQ.Infrastructure.Catalog;

/// <summary>
/// Configuration for the unstructured content catalog (<c>PIQ.Content</c> configuration section).
/// </summary>
public sealed class ContentCatalogOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "PIQ:Content";

    /// <summary>Catalog container that holds PIQ artifacts.</summary>
    public const string DefaultContainerId = "PIQ.Content";

    /// <summary>Human-readable container description.</summary>
    public const string DefaultContainerDescription = "PIQ unstructured research content (filings, transcripts, reports)";

    /// <summary>Identifier of the catalog container that owns artifacts.</summary>
    public string ContainerId { get; init; } = DefaultContainerId;

    /// <summary>Description stored with the container.</summary>
    public string ContainerDescription { get; init; } = DefaultContainerDescription;

    /// <summary>
    /// Storage back-end selector. Only <c>filesystem</c> is shipped in WAVE-1.1; adding a database or blob
    /// back-end is a configuration value plus a single registration arm, never a caller change.
    /// </summary>
    public string Target { get; init; } = "filesystem";

    /// <summary>Root directory for the file-system back-end.</summary>
    public string Root { get; init; } = DefaultRoot;

    /// <summary>Default root: <c>%LOCALAPPDATA%\PIQ\catalog</c> (user-writable and durable).</summary>
    public static string DefaultRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PIQ",
        "catalog");
}
