using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps consensus and forecast periods, earnings intelligence and market statistics
/// (PIQ 05, Domains 6, 7 and 9).
/// </summary>
public sealed class ConsensusPeriodConfiguration : IEntityTypeConfiguration<ConsensusPeriod>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ConsensusPeriod> builder)
    {
        builder.ToTable("ConsensusPeriods");

        builder.Property<Guid>("Id").ValueGeneratedOnAdd();
        builder.HasKey("Id");

        builder.HasOne<OpportunityItem>()
            .WithMany(opportunity => opportunity.ConsensusHistory)
            .HasForeignKey("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // One consensus record per opportunity and forecast period.
        builder.HasIndex("OpportunityId", nameof(ConsensusPeriod.ForecastPeriod)).IsUnique();

        builder.Metadata.ApplyDefaultDecimalPrecision();
    }
}

/// <summary>
/// Maps earnings history, revisions and surprises (PIQ 05, Domain 7).
/// </summary>
public sealed class EarningsIntelligenceConfiguration : IEntityTypeConfiguration<EarningsIntelligence>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EarningsIntelligence> builder)
    {
        builder.ToTable("EarningsIntelligence");

        builder.Property<Guid>("Id").ValueGeneratedOnAdd();
        builder.HasKey("Id");

        builder.HasOne<OpportunityItem>()
            .WithMany()
            .HasForeignKey("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex("OpportunityId", nameof(EarningsIntelligence.EarningsDate)).IsUnique();

        builder.Metadata.ApplyDefaultDecimalPrecision();
    }
}

/// <summary>
/// Maps the market statistics snapshot (PIQ 05, Domain 9). The canonical model treats statistics as a
/// snapshot of the security, so exactly one row per opportunity is permitted.
/// </summary>
public sealed class MarketStatisticsConfiguration : IEntityTypeConfiguration<MarketStatistics>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MarketStatistics> builder)
    {
        builder.ToTable("MarketStatistics");

        builder.Property<Guid>("Id").ValueGeneratedOnAdd();
        builder.HasKey("Id");

        builder.HasOne<OpportunityItem>()
            .WithMany()
            .HasForeignKey("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex("OpportunityId").IsUnique();

        builder.Metadata.ApplyDefaultDecimalPrecision();

        // WAVE-5.2 (WI-0298): the carried price is a nullable decimal, which ApplyDefaultDecimalPrecision skips — the
        // precision is declared here explicitly, the trap every kickoff since WAVE-4.5 has named.
        builder.Property(statistics => statistics.Price)
            .HasPrecision(PersistenceConventions.MoneyPrecision, PersistenceConventions.MoneyScale);

        // Beta and price/earnings ratio need more scale than monetary amounts.
        foreach (var property in builder.Metadata.GetProperties())
        {
            if (property.Name is nameof(MarketStatistics.Beta) or nameof(MarketStatistics.PERatio) or nameof(MarketStatistics.DividendYield))
            {
                property.SetPrecision(PersistenceConventions.RatioPrecision);
                property.SetScale(PersistenceConventions.RatioScale);
            }
        }
    }
}
