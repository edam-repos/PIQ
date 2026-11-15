using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the composite intelligence assessment history (WI-0025). Each row keeps every score with the fingerprint of
/// the evidence it was computed from and the seven sub-scores as JSON, so a composite can be reproduced and a later
/// recalculation can be shown to have moved because the evidence moved (DEC-026, DEC-039).
/// </summary>
public sealed class OpportunityMetricAssessmentConfiguration : IEntityTypeConfiguration<OpportunityMetricAssessment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OpportunityMetricAssessment> builder)
    {
        builder.ToTable("OpportunityMetricAssessments");
        builder.HasKey(assessment => assessment.AssessmentId);
        builder.Property(assessment => assessment.AssessmentId).ValueGeneratedNever();

        builder.Property(assessment => assessment.EvidenceFingerprint)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(assessment => assessment.Rationale)
            .HasColumnType(PersistenceConventions.LongTextColumnType);
        builder.Property(assessment => assessment.DimensionDetailJson)
            .HasColumnType(PersistenceConventions.LongTextColumnType);

        builder.HasOne<OpportunityItem>()
            .WithMany()
            .HasForeignKey(assessment => assessment.OpportunityId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // The questions asked of this table are "what does the opportunity score now" and "what did it score when
        // that event landed", so both orders are indexed.
        builder.HasIndex(assessment => new { assessment.OpportunityId, assessment.CalculatedAt });
        builder.HasIndex(assessment => assessment.TriggerEventId);

        builder.Metadata.ApplyDefaultDecimalPrecision();
        builder.Metadata.ApplyDefaultStringLength();
    }
}
