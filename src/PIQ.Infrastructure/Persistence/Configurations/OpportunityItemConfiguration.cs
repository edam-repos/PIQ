using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the canonical opportunity aggregate root and the profiles that share its identity
/// (PIQ 05 Domains 1, 2, 3, 9 and 17). Profiles are owned types: they cannot exist without an
/// opportunity and are stored in their own tables keyed by <c>OpportunityId</c>.
/// </summary>
public sealed class OpportunityItemConfiguration : IEntityTypeConfiguration<OpportunityItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OpportunityItem> builder)
    {
        builder.ToTable("Opportunities");
        builder.HasKey(opportunity => opportunity.OpportunityId);
        builder.Property(opportunity => opportunity.OpportunityId).ValueGeneratedNever();

        // WAVE-3.21 (DEC-146): the archive state is its own fact on the opportunity, never IsActive. Both columns are
        // nullable and no index is added: the list filter reads the whole tracked set anyway, and the unique symbol
        // index already owns "one row per ticker".
        builder.Property(opportunity => opportunity.ArchivedAt);
        builder.Property(opportunity => opportunity.ArchivedBy)
            .HasMaxLength(OpportunityItem.ArchivedByMaximumLength);

        ConfigureSecurityIdentity(builder);
        ConfigureCompanyProfile(builder);
        ConfigureIndustryProfile(builder);
        ConfigureMetrics(builder);
    }

    private static void ConfigureSecurityIdentity(EntityTypeBuilder<OpportunityItem> builder)
    {
        builder.OwnsOne(opportunity => opportunity.Identity, identity =>
        {
            identity.ToTable("SecurityIdentities");
            identity.WithOwner().HasForeignKey("OpportunityId");

            identity.Property(security => security.Symbol)
                .HasMaxLength(PersistenceConventions.ShortCodeLength);
            identity.Property(security => security.Currency)
                .HasMaxLength(PersistenceConventions.ShortCodeLength);
            identity.Property(security => security.AssetType)
                .HasMaxLength(PersistenceConventions.ShortCodeLength);
            identity.Property(security => security.Exchange)
                .HasMaxLength(PersistenceConventions.ClassificationLength);
            identity.Property(security => security.Sector)
                .HasMaxLength(PersistenceConventions.ClassificationLength);
            identity.Property(security => security.Industry)
                .HasMaxLength(PersistenceConventions.ClassificationLength);
            identity.Property(security => security.SubIndustry)
                .HasMaxLength(PersistenceConventions.ClassificationLength);
            identity.Property(security => security.Country)
                .HasMaxLength(PersistenceConventions.ClassificationLength);

            // "Every opportunity shall have a single authoritative identity" (PIQ 05): a symbol may be
            // held by exactly one canonical opportunity.
            identity.HasIndex(security => security.Symbol).IsUnique();
            identity.HasIndex(security => security.Sector);

            identity.OwnedEntityType.ApplyDefaultStringLength();
        });
    }

    private static void ConfigureCompanyProfile(EntityTypeBuilder<OpportunityItem> builder)
    {
        builder.OwnsOne(opportunity => opportunity.CompanyProfile, company =>
        {
            company.ToTable("CompanyProfiles");
            company.WithOwner().HasForeignKey("OpportunityId");

            company.Property(profile => profile.BusinessDescription)
                .HasColumnType(PersistenceConventions.LongTextColumnType);
            company.Property(profile => profile.BusinessModel)
                .HasColumnType(PersistenceConventions.LongTextColumnType);
            company.Property(profile => profile.MissionStatement)
                .HasColumnType(PersistenceConventions.LongTextColumnType);

            company.OwnsMany(profile => profile.Products, products =>
            {
                products.ToTable("CompanyProducts");
                products.WithOwner().HasForeignKey("OpportunityId");
                products.HasIndex("OpportunityId");
                products.Property(product => product.Name)
                    .HasMaxLength(PersistenceConventions.DefaultStringLength);
                products.Property(product => product.Description)
                    .HasColumnType(PersistenceConventions.LongTextColumnType);
                products.OwnedEntityType.ApplyDefaultDecimalPrecision();
            });

            company.OwnsMany(profile => profile.Services, services =>
            {
                services.ToTable("CompanyServices");
                services.WithOwner().HasForeignKey("OpportunityId");
                services.HasIndex("OpportunityId");
                services.Property(service => service.Name)
                    .HasMaxLength(PersistenceConventions.DefaultStringLength);
                services.Property(service => service.Description)
                    .HasColumnType(PersistenceConventions.LongTextColumnType);
                services.OwnedEntityType.ApplyDefaultDecimalPrecision();
            });

            company.OwnedEntityType.ApplyDefaultStringLength();
        });
    }

    private static void ConfigureIndustryProfile(EntityTypeBuilder<OpportunityItem> builder)
    {
        builder.OwnsOne(opportunity => opportunity.IndustryProfile, industry =>
        {
            industry.ToTable("IndustryProfiles");
            industry.WithOwner().HasForeignKey("OpportunityId");

            industry.Property(profile => profile.Sector)
                .HasMaxLength(PersistenceConventions.ClassificationLength);
            industry.Property(profile => profile.Industry)
                .HasMaxLength(PersistenceConventions.ClassificationLength);
            industry.Property(profile => profile.IndustrySummary)
                .HasColumnType(PersistenceConventions.LongTextColumnType);

            industry.HasIndex(profile => profile.Sector);

            industry.OwnsMany(profile => profile.Trends, trends =>
            {
                trends.ToTable("IndustryTrends");
                trends.WithOwner().HasForeignKey("OpportunityId");
                trends.HasIndex("OpportunityId");
                trends.Property(trend => trend.Name)
                    .HasMaxLength(PersistenceConventions.DefaultStringLength);
                trends.Property(trend => trend.Description)
                    .HasColumnType(PersistenceConventions.LongTextColumnType);
                trends.OwnedEntityType.ApplyDefaultStringLength();
            });

            industry.OwnsMany(profile => profile.Risks, risks =>
            {
                risks.ToTable("IndustryRisks");
                risks.WithOwner().HasForeignKey("OpportunityId");
                risks.HasIndex("OpportunityId");
                risks.Property(risk => risk.Name)
                    .HasMaxLength(PersistenceConventions.DefaultStringLength);
                risks.Property(risk => risk.Description)
                    .HasColumnType(PersistenceConventions.LongTextColumnType);
                risks.OwnedEntityType.ApplyDefaultStringLength();
            });

            industry.OwnsMany(profile => profile.IndustryEvents, events =>
            {
                events.ToTable("IndustryEvents");
                events.WithOwner().HasForeignKey("OpportunityId");
                events.HasIndex("OpportunityId", nameof(IndustryEvent.EventDate));
                events.Property(industryEvent => industryEvent.Title)
                    .HasMaxLength(PersistenceConventions.DefaultStringLength);
                events.Property(industryEvent => industryEvent.Summary)
                    .HasColumnType(PersistenceConventions.LongTextColumnType);
                events.Property(industryEvent => industryEvent.EventType)
                    .HasMaxLength(PersistenceConventions.ClassificationLength);
                events.Property(industryEvent => industryEvent.ImpactClassification)
                    .HasMaxLength(PersistenceConventions.ClassificationLength);
                events.OwnedEntityType.ApplyDefaultStringLength();
            });

            industry.OwnedEntityType.ApplyDefaultStringLength();
        });
    }

    private static void ConfigureMetrics(EntityTypeBuilder<OpportunityItem> builder)
    {
        builder.OwnsOne(opportunity => opportunity.Metrics, metrics =>
        {
            metrics.ToTable("OpportunityMetrics");
            metrics.WithOwner().HasForeignKey("OpportunityId");
            metrics.OwnedEntityType.ApplyDefaultDecimalPrecision();
        });
    }
}
