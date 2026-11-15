using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the living investment thesis and its assumptions, risks and catalysts
/// (PIQ 05, Domain 11). The thesis is a real entity with its own identity (<c>ThesisId</c>) because it
/// has an independent lifecycle (Created → Validated → Monitored → Challenged → Adjusted → Retired),
/// and it relates one-to-one to its opportunity.
/// </summary>
public sealed class InvestmentThesisConfiguration : IEntityTypeConfiguration<InvestmentThesis>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<InvestmentThesis> builder)
    {
        builder.ToTable("InvestmentTheses");
        builder.HasKey(thesis => thesis.ThesisId);
        builder.Property(thesis => thesis.ThesisId).ValueGeneratedNever();

        builder.Property(thesis => thesis.ThesisStatement)
            .HasColumnType(PersistenceConventions.LongTextColumnType);

        // The lifecycle state is stored as its name, not its ordinal: a database reader must not need the enum
        // to know that 3 means Challenged (WI-0022).
        builder.Property(thesis => thesis.LifecycleState)
            .HasConversion<string>()
            .HasMaxLength(PersistenceConventions.ClassificationLength);

        // One thesis per opportunity, enforced by a unique foreign key.
        builder.HasOne<OpportunityItem>()
            .WithOne(opportunity => opportunity.Thesis)
            .HasForeignKey<InvestmentThesis>("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex("OpportunityId").IsUnique();
        builder.HasIndex(thesis => thesis.ThesisHealthScore);
        builder.HasIndex(thesis => thesis.LifecycleState);

        builder.OwnsMany(thesis => thesis.Assumptions, assumptions =>
        {
            assumptions.ToTable("ThesisAssumptions");
            assumptions.WithOwner().HasForeignKey("ThesisId");
            assumptions.HasIndex("ThesisId");
            assumptions.Property(assumption => assumption.Statement)
                .HasColumnType(PersistenceConventions.LongTextColumnType);
            assumptions.Property(assumption => assumption.ValidationStatus)
                .HasMaxLength(PersistenceConventions.ClassificationLength);
            assumptions.OwnedEntityType.ApplyDefaultDecimalPrecision();
            assumptions.OwnedEntityType.ApplyDefaultStringLength();
        });

        builder.OwnsMany(thesis => thesis.Risks, risks =>
        {
            risks.ToTable("ThesisRiskFactors");
            risks.WithOwner().HasForeignKey("ThesisId");
            risks.HasIndex("ThesisId");
            risks.Property(risk => risk.Name)
                .HasMaxLength(PersistenceConventions.DefaultStringLength);
            risks.Property(risk => risk.Description)
                .HasColumnType(PersistenceConventions.LongTextColumnType);
            risks.Property(risk => risk.Mitigation)
                .HasColumnType(PersistenceConventions.LongTextColumnType);
            risks.OwnedEntityType.ApplyDefaultDecimalPrecision();
            risks.OwnedEntityType.ApplyDefaultStringLength();
        });

        builder.OwnsMany(thesis => thesis.Catalysts, catalysts =>
        {
            catalysts.ToTable("ThesisCatalysts");
            catalysts.WithOwner().HasForeignKey("ThesisId");
            catalysts.HasIndex("ThesisId");
            catalysts.HasIndex(catalyst => catalyst.ExpectedDate);
            catalysts.Property(catalyst => catalyst.Name)
                .HasMaxLength(PersistenceConventions.DefaultStringLength);
            catalysts.Property(catalyst => catalyst.Description)
                .HasColumnType(PersistenceConventions.LongTextColumnType);
            catalysts.OwnedEntityType.ApplyDefaultStringLength();
        });

        builder.Metadata.ApplyDefaultDecimalPrecision();
    }
}
