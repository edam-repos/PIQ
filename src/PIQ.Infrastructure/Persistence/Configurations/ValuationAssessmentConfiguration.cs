using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps one recorded spectrum (<c>WAVE-4.5</c>, <c>WI-0249</c>, <c>DEC-184</c>): the composites, the weighted value and the two
/// spread measures as columns a reader can query, the per-method detail as one document, and no path that updates a row.
/// </summary>
/// <remarks>
/// <para>
/// <b>The set is named, not joined.</b> The row carries <c>AssumptionSetId</c> and <c>Version</c> without a foreign key: the set
/// is never deleted (it is superseded, <c>DEC-179</c>), and a second cascade path from the opportunity would be refused by the
/// database rather than adding anything a reader uses. The identifier is what makes the row attributable; the join would only
/// make a cascade decide what an assessment may outlive.
/// </para>
/// <para>
/// <b>Every money column declares its precision explicitly.</b> ApplyDefaultDecimalPrecision matches <c>typeof(decimal)</c> only,
/// so a nullable <c>decimal?</c> would land as EF's default — the blind spot the <c>WAVE-4.5</c> kickoff names as a paid-for trap.
/// </para>
/// </remarks>
public sealed class ValuationAssessmentConfiguration : IEntityTypeConfiguration<ValuationAssessment>
{
    /// <summary>Length of a fingerprint column: a SHA-256 digest written hexadecimally.</summary>
    public const int FingerprintLength = 64;

    /// <summary>Longest rationale accepted, matching the column.</summary>
    public const int RationaleLength = 1024;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ValuationAssessment> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ValuationAssessments");
        builder.HasKey(assessment => assessment.AssessmentId);
        builder.Property(assessment => assessment.AssessmentId).ValueGeneratedNever();

        builder.HasOne<OpportunityItem>()
            .WithMany()
            .HasForeignKey(assessment => assessment.OpportunityId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(assessment => assessment.AssumptionSetFingerprint)
            .HasMaxLength(FingerprintLength)
            .IsRequired();

        builder.Property(assessment => assessment.EvidenceFingerprint)
            .HasMaxLength(FingerprintLength)
            .IsRequired();

        builder.Property(assessment => assessment.Rationale)
            .HasMaxLength(RationaleLength)
            .IsRequired();

        builder.Property(assessment => assessment.Author)
            .HasMaxLength(PersistenceConventions.ClassificationLength)
            .IsRequired();

        builder.Property(assessment => assessment.SpectrumJson)
            .HasColumnType(PersistenceConventions.LongTextColumnType)
            .IsRequired();

        foreach (var money in new[]
                 {
                     nameof(ValuationAssessment.BearComposite),
                     nameof(ValuationAssessment.BaseComposite),
                     nameof(ValuationAssessment.BullComposite),
                     nameof(ValuationAssessment.WeightedValue),
                     nameof(ValuationAssessment.Dispersion),
                     nameof(ValuationAssessment.RangeLow),
                     nameof(ValuationAssessment.RangeHigh),
                     nameof(ValuationAssessment.Disagreement),
                     nameof(ValuationAssessment.DisagreementPercent),
                     nameof(ValuationAssessment.FloorPerShare),
                     nameof(ValuationAssessment.LastClose),
                 })
        {
            builder.Property<decimal?>(money)
                .HasPrecision(PersistenceConventions.MoneyPrecision, PersistenceConventions.MoneyScale);
        }

        builder.Property<decimal?>(nameof(ValuationAssessment.ProbabilityMass))
            .HasPrecision(PersistenceConventions.RatioPrecision, PersistenceConventions.RatioScale);

        // The read is "the latest assessment for this opportunity", so the index is exactly that question.
        builder.HasIndex(assessment => new { assessment.OpportunityId, assessment.CalculatedAt })
            .HasDatabaseName("IX_ValuationAssessments_Opportunity_CalculatedAt");

        // A re-run over the same inputs and the same evidence writes the same digest; the index lets an operator see the
        // repeats rather than leaving them invisible in the table.
        builder.HasIndex(assessment => new { assessment.OpportunityId, assessment.EvidenceFingerprint })
            .HasDatabaseName("IX_ValuationAssessments_Opportunity_Fingerprint");

        // One assessment per opportunity's recorded instant is not a rule worth a unique index — two runs in the same
        // millisecond are indistinguishable from a replay, and refusing the second would lose a row rather than a duplicate.
        builder.HasIndex(assessment => assessment.AssumptionSetId)
            .HasDatabaseName("IX_ValuationAssessments_AssumptionSet");
    }
}
