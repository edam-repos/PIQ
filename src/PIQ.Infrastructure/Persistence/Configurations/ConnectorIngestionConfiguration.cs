using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Connectors;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the ingestion heartbeat (PIQ 07 §2: a scheduled run may be late, never silently absent) and the
/// fact-level provenance rows that make re-delivery idempotent and corrections visible (PIQ 07 §5.2).
/// These are platform metadata, not canonical PIQ 05 entities, so they live beside the opportunity and
/// carry no ownership relationship to it.
/// </summary>
public sealed class ConnectorIngestionRunConfiguration : IEntityTypeConfiguration<ConnectorIngestionRun>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ConnectorIngestionRun> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ConnectorIngestionRuns");
        builder.HasKey(run => run.RunId);
        builder.Property(run => run.RunId).ValueGeneratedNever();

        builder.Property(run => run.ProviderId).HasMaxLength(64).IsRequired();
        builder.Property(run => run.Dataset).HasMaxLength(128).IsRequired();
        builder.Property(run => run.JobId).HasMaxLength(256);
        builder.Property(run => run.Detail).HasColumnType(PersistenceConventions.LongTextColumnType);

        builder.Property(run => run.Category)
            .HasConversion<string>()
            .HasMaxLength(PersistenceConventions.ShortCodeLength)
            .IsRequired();
        builder.Property(run => run.Outcome)
            .HasConversion<string>()
            .HasMaxLength(PersistenceConventions.ShortCodeLength)
            .IsRequired();

        builder.HasIndex(run => new { run.ProviderId, run.StartedAt });
        builder.HasIndex(run => new { run.Category, run.StartedAt });
        builder.HasIndex(run => run.OpportunityId);

        // A heartbeat may be platform-wide (no opportunity), so the reference is nullable and cleared when
        // the opportunity is removed rather than cascading a delete into audit history.
        builder.HasOne<PIQ.Domain.Models.OpportunityItem>()
            .WithMany()
            .HasForeignKey(run => run.OpportunityId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

/// <summary>
/// Maps one provenance row per delivered fact. The unique fingerprint is the idempotency guarantee: the
/// same provider delivering the same value for the same natural key and effective date is recorded once.
/// </summary>
public sealed class ConnectorIngestionRecordConfiguration : IEntityTypeConfiguration<ConnectorIngestionRecord>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ConnectorIngestionRecord> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ConnectorIngestionRecords");
        builder.HasKey(record => record.RecordId);
        builder.Property(record => record.RecordId).ValueGeneratedNever();

        builder.Property(record => record.ProviderId).HasMaxLength(64).IsRequired();
        builder.Property(record => record.Feed).HasMaxLength(256).IsRequired();
        builder.Property(record => record.TermsVersion).HasMaxLength(128).IsRequired();
        builder.Property(record => record.EntityType).HasMaxLength(64).IsRequired();
        builder.Property(record => record.Fingerprint).HasMaxLength(64).IsRequired();
        builder.Property(record => record.NaturalKey).HasMaxLength(512).IsRequired();
        builder.Property(record => record.CatalogPath).HasMaxLength(1024);

        builder.Property(record => record.Category)
            .HasConversion<string>()
            .HasMaxLength(PersistenceConventions.ShortCodeLength)
            .IsRequired();

        // One row per delivered fact: re-delivery cannot double-count, a correction creates a new row.
        builder.HasIndex(record => record.Fingerprint).IsUnique();
        builder.HasIndex(record => new { record.OpportunityId, record.EffectiveDate });
        builder.HasIndex(record => new { record.ProviderId, record.EntityType });
        builder.HasIndex(record => record.RunId);

        // Provenance belongs to the run that delivered it; deleting the run deletes its facts' provenance.
        builder.HasOne<ConnectorIngestionRun>()
            .WithMany()
            .HasForeignKey(record => record.RunId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
