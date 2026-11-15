using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps performance attribution, expectation governance and the knowledge repository
/// (PIQ 05, Domains 14, 15 and 16).
/// </summary>
public sealed class PerformanceRecordConfiguration : IEntityTypeConfiguration<PerformanceRecord>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PerformanceRecord> builder)
    {
        builder.ToTable("PerformanceRecords");

        builder.Property<Guid>("Id").ValueGeneratedOnAdd();
        builder.HasKey("Id");

        builder.HasOne<OpportunityItem>()
            .WithMany(opportunity => opportunity.PerformanceHistory)
            .HasForeignKey("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex("OpportunityId", nameof(PerformanceRecord.MeasurementDate)).IsUnique();

        // The strategy is a name from a closed set (DEC-044), so it is bounded like the other classifications
        // rather than left as an unbounded string the schema cannot police.
        builder.Property(nameof(PerformanceRecord.Strategy))
            .HasMaxLength(PersistenceConventions.ShortCodeLength);

        builder.Metadata.ApplyDefaultDecimalPrecision();

        foreach (var property in builder.Metadata.GetProperties())
        {
            if (property.Name == nameof(PerformanceRecord.SharpeRatio))
            {
                property.SetPrecision(PersistenceConventions.RatioPrecision);
                property.SetScale(PersistenceConventions.RatioScale);
            }
        }
    }
}

/// <summary>
/// Maps expectation governance records (PIQ 05, Domain 14). Expectations are stored separately from
/// realized facts so variance can be measured when an outcome lands.
/// </summary>
public sealed class ExpectationRecordConfiguration : IEntityTypeConfiguration<ExpectationRecord>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ExpectationRecord> builder)
    {
        builder.ToTable("ExpectationRecords");

        builder.Property<Guid>("Id").ValueGeneratedOnAdd();
        builder.HasKey("Id");

        builder.Property(expectation => expectation.ExpectationType)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(expectation => expectation.Status)
            .HasMaxLength(PersistenceConventions.ShortCodeLength);

        builder.HasOne<OpportunityItem>()
            .WithMany(opportunity => opportunity.Expectations)
            .HasForeignKey("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex("OpportunityId", nameof(ExpectationRecord.CreatedDate));
        builder.HasIndex(expectation => expectation.Status);

        builder.Metadata.ApplyDefaultDecimalPrecision();
        builder.Metadata.ApplyDefaultStringLength();
    }
}

/// <summary>
/// Maps knowledge artifacts and digital investment memory records (PIQ 05, Domain 16). Binary and
/// unstructured content is stored by <c>Edam.Data.Catalog</c> (WAVE-1.1 WI-0009); this row holds the
/// canonical metadata and the searchable text projection.
/// </summary>
public sealed class KnowledgeArtifactConfiguration : IEntityTypeConfiguration<KnowledgeArtifact>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<KnowledgeArtifact> builder)
    {
        builder.ToTable("KnowledgeArtifacts");
        builder.HasKey(artifact => artifact.ArtifactId);
        builder.Property(artifact => artifact.ArtifactId).ValueGeneratedNever();

        builder.Property(artifact => artifact.ArtifactType)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(artifact => artifact.Source)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);
        builder.Property(artifact => artifact.Title)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);
        builder.Property(artifact => artifact.Content)
            .HasColumnType(PersistenceConventions.LongTextColumnType);
        builder.Property(artifact => artifact.RelevanceCategory)
            .HasMaxLength(PersistenceConventions.ClassificationLength);

        builder.HasOne<OpportunityItem>()
            .WithMany(opportunity => opportunity.KnowledgeBase)
            .HasForeignKey("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex("OpportunityId", nameof(KnowledgeArtifact.CreatedDate));
        builder.HasIndex(artifact => artifact.ArtifactType);

        builder.Metadata.ApplyDefaultStringLength();
    }
}
