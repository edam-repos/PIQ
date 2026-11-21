using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the expectation-governance and scenario assessments (WI-0026). Each row keeps the three scenarios, the
/// realised-variance reading and the fingerprint of the evidence the analysis used.
/// </summary>
public sealed class ExpectationScenarioAssessmentConfiguration : IEntityTypeConfiguration<ExpectationScenarioAssessment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ExpectationScenarioAssessment> builder)
    {
        builder.ToTable("ExpectationScenarioAssessments");
        builder.HasKey(assessment => assessment.AssessmentId);
        builder.Property(assessment => assessment.AssessmentId).ValueGeneratedNever();

        builder.Property(assessment => assessment.ExpectationType)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(assessment => assessment.EvidenceFingerprint)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(assessment => assessment.Rationale)
            .HasColumnType(PersistenceConventions.LongTextColumnType);

        builder.HasOne<OpportunityItem>()
            .WithMany()
            .HasForeignKey(assessment => assessment.OpportunityId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(assessment => new { assessment.OpportunityId, assessment.CalculatedAt });

        builder.Metadata.ApplyDefaultDecimalPrecision();
        builder.Metadata.ApplyDefaultStringLength();
    }
}

/// <summary>
/// Maps the event recalibration audit trail (WI-0029). One row per event that moved a score without a person moving
/// it, carrying the four pipeline steps' conclusions.
/// </summary>
public sealed class EventRecalibrationConfiguration : IEntityTypeConfiguration<EventRecalibration>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EventRecalibration> builder)
    {
        builder.ToTable("EventRecalibrations");
        builder.HasKey(recalibration => recalibration.RecalibrationId);
        builder.Property(recalibration => recalibration.RecalibrationId).ValueGeneratedNever();

        builder.Property(recalibration => recalibration.EventType)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(recalibration => recalibration.EventTitle)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);
        builder.Property(recalibration => recalibration.Classification)
            .HasMaxLength(PersistenceConventions.ClassificationLength);
        builder.Property(recalibration => recalibration.ImpactedAssumptionIdsJson)
            .HasColumnType(PersistenceConventions.LongTextColumnType);
        builder.Property(recalibration => recalibration.Rationale)
            .HasColumnType(PersistenceConventions.LongTextColumnType);

        builder.HasOne<OpportunityItem>()
            .WithMany()
            .HasForeignKey(recalibration => recalibration.OpportunityId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(recalibration => new { recalibration.OpportunityId, recalibration.OccurredAt });
        builder.HasIndex(recalibration => recalibration.TriggerEventId);

        builder.Metadata.ApplyDefaultDecimalPrecision();
        builder.Metadata.ApplyDefaultStringLength();
    }
}

/// <summary>
/// Maps the visible notifications an event recalibration raises (WI-0029).
/// </summary>
public sealed class UserNotificationConfiguration : IEntityTypeConfiguration<UserNotification>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<UserNotification> builder)
    {
        builder.ToTable("UserNotifications");
        builder.HasKey(notification => notification.NotificationId);
        builder.Property(notification => notification.NotificationId).ValueGeneratedNever();

        builder.Property(notification => notification.Title)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);
        builder.Property(notification => notification.Message)
            .HasColumnType(PersistenceConventions.LongTextColumnType);
        builder.Property(notification => notification.Severity)
            .HasMaxLength(PersistenceConventions.ShortCodeLength);

        builder.HasOne<OpportunityItem>()
            .WithMany()
            .HasForeignKey(notification => notification.OpportunityId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // The read the notification centre performs is "unread first, newest first", scoped to what is unread.
        builder.HasIndex(notification => new { notification.IsRead, notification.CreatedAt });
        builder.HasIndex(notification => notification.OpportunityId);

        builder.Metadata.ApplyDefaultDecimalPrecision();
        builder.Metadata.ApplyDefaultStringLength();
    }
}
