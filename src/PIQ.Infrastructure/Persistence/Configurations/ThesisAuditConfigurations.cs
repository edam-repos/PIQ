using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the thesis lifecycle audit trail (WI-0022). The rows live beside the thesis rather than inside it
/// because the thesis's child collections are owned types that EF rewrites on save: an audit trail kept there
/// would be deleted by the next edit of an assumption (DEC-027).
/// </summary>
public sealed class ThesisLifecycleTransitionConfiguration : IEntityTypeConfiguration<ThesisLifecycleTransition>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ThesisLifecycleTransition> builder)
    {
        builder.ToTable("ThesisLifecycleTransitions");
        builder.HasKey(transition => transition.TransitionId);
        builder.Property(transition => transition.TransitionId).ValueGeneratedNever();

        builder.Property(transition => transition.FromState)
            .HasConversion<string>()
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(transition => transition.ToState)
            .HasConversion<string>()
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(transition => transition.Reason)
            .HasColumnType(PersistenceConventions.LongTextColumnType);
        builder.Property(transition => transition.ActorName)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);

        builder.HasOne<InvestmentThesis>()
            .WithMany()
            .HasForeignKey(transition => transition.ThesisId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // The audit question is always "what happened to this thesis, in order" or "what changed that day".
        builder.HasIndex(transition => new { transition.ThesisId, transition.OccurredAt });
        builder.HasIndex(transition => new { transition.OpportunityId, transition.OccurredAt });

        builder.Metadata.ApplyDefaultStringLength();
    }
}

/// <summary>
/// Maps the thesis health assessment history (WI-0023). Each row keeps the score, the evidence fingerprint it
/// was computed from and the review flag, so a degraded score can be shown to have moved rather than merely
/// replaced (DEC-026).
/// </summary>
public sealed class ThesisHealthAssessmentConfiguration : IEntityTypeConfiguration<ThesisHealthAssessment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ThesisHealthAssessment> builder)
    {
        builder.ToTable("ThesisHealthAssessments");
        builder.HasKey(assessment => assessment.AssessmentId);
        builder.Property(assessment => assessment.AssessmentId).ValueGeneratedNever();

        builder.Property(assessment => assessment.EvidenceFingerprint)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(assessment => assessment.Rationale)
            .HasColumnType(PersistenceConventions.LongTextColumnType);

        builder.HasOne<InvestmentThesis>()
            .WithMany()
            .HasForeignKey(assessment => assessment.ThesisId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(assessment => new { assessment.ThesisId, assessment.AssessedAt });
        builder.HasIndex(assessment => new { assessment.OpportunityId, assessment.AssessedAt });

        builder.Metadata.ApplyDefaultDecimalPrecision();
        builder.Metadata.ApplyDefaultStringLength();
    }
}

/// <summary>
/// Maps the thesis content revision trail (WI-0078). A revision stores a digest per section rather than the text it
/// describes, so the thesis stays the single record of what it says while the trail proves who changed which part
/// and when (DEC-032).
/// </summary>
public sealed class ThesisContentRevisionConfiguration : IEntityTypeConfiguration<ThesisContentRevision>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ThesisContentRevision> builder)
    {
        builder.ToTable("ThesisContentRevisions");
        builder.HasKey(revision => revision.RevisionId);
        builder.Property(revision => revision.RevisionId).ValueGeneratedNever();

        builder.Property(revision => revision.ActorName)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);
        builder.Property(revision => revision.ChangeSummary)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(revision => revision.StatementFingerprint)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(revision => revision.AssumptionsFingerprint)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(revision => revision.RisksFingerprint)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(revision => revision.CatalystsFingerprint)
            .HasMaxLength(PersistenceConventions.ClassificationLength);

        builder.HasOne<InvestmentThesis>()
            .WithMany()
            .HasForeignKey(revision => revision.ThesisId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // "Who changed this thesis, in order" and "who edited anything that day" are the two questions asked.
        builder.HasIndex(revision => new { revision.ThesisId, revision.OccurredAt });
        builder.HasIndex(revision => new { revision.OpportunityId, revision.OccurredAt });

        builder.Metadata.ApplyDefaultStringLength();
    }
}
