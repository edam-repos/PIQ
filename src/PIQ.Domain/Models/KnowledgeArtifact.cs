namespace PIQ.Domain.Models;

/// <summary>
/// Digital investment memory artifact (PIQ 05, Domain 16 - Knowledge Repository).
/// Supports agent knowledge and the institutional learning loop. Binary and unstructured content
/// itself is held by the Edam.Data.Catalog; this record carries the catalog metadata and summary.
/// </summary>
public class KnowledgeArtifact
{
    /// <summary>Authoritative identifier for the artifact.</summary>
    public Guid ArtifactId { get; set; }

    /// <summary>Artifact category (EarningsTranscript, SecFiling, AnalystReport, AgentSummary, LessonLearned, ...).</summary>
    public string ArtifactType { get; set; } = string.Empty;

    /// <summary>Originating source of the artifact.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Human-readable title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Extracted or generated text content indexed for full-text search.</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>Date the artifact was created or acquired.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Relevance classification used for retrieval and routing.</summary>
    public string RelevanceCategory { get; set; } = string.Empty;
}
