using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps corporate events and news intelligence (PIQ 05, Domains 12 and 13). The searchable text of both
/// is also indexed in PostgreSQL (tsvector) by WAVE-1.2; the relational row keeps the canonical
/// structured projection and the foreign key to the opportunity.
/// </summary>
public sealed class CorporateEventConfiguration : IEntityTypeConfiguration<CorporateEvent>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CorporateEvent> builder)
    {
        builder.ToTable("CorporateEvents");

        builder.Property<Guid>("Id").ValueGeneratedOnAdd();
        builder.HasKey("Id");

        builder.Property(corporateEvent => corporateEvent.EventType)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(corporateEvent => corporateEvent.Title)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);
        builder.Property(corporateEvent => corporateEvent.Summary)
            .HasColumnType(PersistenceConventions.LongTextColumnType);
        builder.Property(corporateEvent => corporateEvent.ImpactClassification)
            .HasMaxLength(PersistenceConventions.ClassificationLength);

        builder.HasOne<OpportunityItem>()
            .WithMany(opportunity => opportunity.Events)
            .HasForeignKey("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex("OpportunityId", nameof(CorporateEvent.EventDate));
        builder.HasIndex(corporateEvent => corporateEvent.ImpactClassification);

        builder.Metadata.ApplyDefaultDecimalPrecision();
        builder.Metadata.ApplyDefaultStringLength();
    }
}

/// <summary>
/// Maps news intelligence items (PIQ 05, Domain 13).
/// </summary>
public sealed class NewsItemConfiguration : IEntityTypeConfiguration<NewsItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<NewsItem> builder)
    {
        builder.ToTable("NewsItems");

        builder.Property<Guid>("Id").ValueGeneratedOnAdd();
        builder.HasKey("Id");

        builder.Property(news => news.Source)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);
        builder.Property(news => news.Headline)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);
        builder.Property(news => news.Summary)
            .HasColumnType(PersistenceConventions.LongTextColumnType);
        builder.Property(news => news.Sentiment)
            .HasMaxLength(PersistenceConventions.ShortCodeLength);
        builder.Property(news => news.Category)
            .HasMaxLength(PersistenceConventions.ClassificationLength);

        builder.HasOne<OpportunityItem>()
            .WithMany(opportunity => opportunity.News)
            .HasForeignKey("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex("OpportunityId", nameof(NewsItem.PublishedDate));
        builder.HasIndex(news => news.Sentiment);

        builder.Metadata.ApplyDefaultStringLength();
    }
}
