using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps one recorded staged plan (<c>WAVE-4.6</c>, <c>WI-0251</c>, <c>DEC-185</c>): the shape discriminator, the ladder as one
/// document, the instalment terms as columns, the recorded inputs the plan named, and no path that updates a row.
/// </summary>
/// <remarks>
/// <para>
/// <b>Every decimal declares its precision explicitly.</b> <c>ApplyDefaultDecimalPrecision</c> matches <c>typeof(decimal)</c>
/// only, so a nullable <c>decimal?</c> lands as EF's default — the blind spot the <c>WAVE-4.5</c> and <c>WAVE-4.6</c> kickoffs
/// name as a paid-for trap. The money columns take the money scale and the margin takes the ratio scale.
/// </para>
/// <para>
/// <b>The assessment is named, not joined.</b> The row carries <c>AssessmentId</c> and the set's id and version without a foreign
/// key: an assessment is never deleted (and cascades with its opportunity in any case), and the plan's own attribution is what a
/// reader needs. The opportunity foreign key is the one cascade path.
/// </para>
/// </remarks>
public sealed class ValuationExecutionPlanConfiguration : IEntityTypeConfiguration<ValuationExecutionPlan>
{
    /// <summary>Longest rationale accepted, matching the column.</summary>
    public const int RationaleLength = 1024;

    /// <summary>Longest not-an-order statement accepted, matching the column.</summary>
    public const int StatementLength = 512;

    /// <summary>Longest shape or cadence name accepted, matching the columns.</summary>
    public const int NameLength = 32;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ValuationExecutionPlan> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ValuationExecutionPlans");
        builder.HasKey(plan => plan.PlanId);
        builder.Property(plan => plan.PlanId).ValueGeneratedNever();

        builder.HasOne<OpportunityItem>()
            .WithMany()
            .HasForeignKey(plan => plan.OpportunityId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(plan => plan.Shape)
            .HasMaxLength(NameLength)
            .IsRequired();

        builder.Property(plan => plan.TranchesJson)
            .HasColumnType(PersistenceConventions.LongTextColumnType)
            .IsRequired();

        builder.Property(plan => plan.InstalmentCadence)
            .HasMaxLength(NameLength);

        builder.Property(plan => plan.NotAnOrderStatement)
            .HasMaxLength(StatementLength)
            .IsRequired();

        builder.Property(plan => plan.Rationale)
            .HasMaxLength(RationaleLength)
            .IsRequired();

        builder.Property(plan => plan.Author)
            .HasMaxLength(PersistenceConventions.ClassificationLength)
            .IsRequired();

        foreach (var money in new[]
                 {
                     nameof(ValuationExecutionPlan.WeightedValue),
                     nameof(ValuationExecutionPlan.LastClose),
                     nameof(ValuationExecutionPlan.InstalmentAmount),
                 })
        {
            builder.Property<decimal?>(money)
                .HasPrecision(PersistenceConventions.MoneyPrecision, PersistenceConventions.MoneyScale);
        }

        builder.Property<decimal?>(nameof(ValuationExecutionPlan.MarginOfSafety))
            .HasPrecision(PersistenceConventions.RatioPrecision, PersistenceConventions.RatioScale);

        // The read is "the latest plan for this opportunity", so the index is exactly that question.
        builder.HasIndex(plan => new { plan.OpportunityId, plan.RecordedAt })
            .HasDatabaseName("IX_ValuationExecutionPlans_Opportunity_RecordedAt");

        // A plan names the assessment it was built from; the index lets an operator see every plan taken against one value.
        builder.HasIndex(plan => plan.AssessmentId)
            .HasDatabaseName("IX_ValuationExecutionPlans_Assessment");
    }
}
