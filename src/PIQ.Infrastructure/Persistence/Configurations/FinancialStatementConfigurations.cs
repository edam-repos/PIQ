using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps historical financial statements and segment performance
/// (PIQ 05, Domains 4 and 5).
/// </summary>
public sealed class FinancialPeriodConfiguration : IEntityTypeConfiguration<FinancialPeriod>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FinancialPeriod> builder)
    {
        builder.ToTable("FinancialPeriods");
        builder.HasKey(period => period.FinancialPeriodId);
        builder.Property(period => period.FinancialPeriodId).ValueGeneratedNever();

        builder.Property(period => period.FiscalQuarter)
            .HasMaxLength(PersistenceConventions.ShortCodeLength);
        builder.Property(period => period.FiscalYear)
            .HasMaxLength(PersistenceConventions.ShortCodeLength);

        builder.HasOne<OpportunityItem>()
            .WithMany(opportunity => opportunity.FinancialHistory)
            .HasForeignKey("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // One statement per opportunity and period end.
        builder.HasIndex("OpportunityId", nameof(FinancialPeriod.PeriodEndDate)).IsUnique();

        builder.Metadata.ApplyDefaultDecimalPrecision();
        builder.Metadata.ApplyDefaultStringLength();
    }
}

/// <summary>
/// Maps segment and product performance breakdowns (PIQ 05, Domain 5). PIQ 05 does not attach segments
/// to the opportunity root, so the row keeps a foreign key to the opportunity and a natural-key index.
/// </summary>
public sealed class SegmentPerformanceConfiguration : IEntityTypeConfiguration<SegmentPerformance>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SegmentPerformance> builder)
    {
        builder.ToTable("SegmentPerformances");

        builder.Property<Guid>("Id").ValueGeneratedOnAdd();
        builder.HasKey("Id");

        builder.Property(segment => segment.SegmentName)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);
        builder.Property(segment => segment.KeyDrivers)
            .HasColumnType(PersistenceConventions.LongTextColumnType);
        builder.Property(segment => segment.NarrativeSummary)
            .HasColumnType(PersistenceConventions.LongTextColumnType);

        builder.HasOne<OpportunityItem>()
            .WithMany()
            .HasForeignKey("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex("OpportunityId", nameof(SegmentPerformance.SegmentName));

        builder.Metadata.ApplyDefaultDecimalPrecision();
        builder.Metadata.ApplyDefaultStringLength();
    }
}
