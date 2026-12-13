using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps a panel's recorded state (<c>WAVE-4.17</c>, <c>WI-0274</c>): the stable key is the primary key, so a panel has one
/// state and a second row for the same panel is impossible.
/// </summary>
public sealed class PanelRegistrationConfiguration : IEntityTypeConfiguration<PanelRegistration>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PanelRegistration> builder)
    {
        builder.ToTable("PanelRegistrations");
        builder.HasKey(panel => panel.PanelKey);

        builder.Property(panel => panel.PanelKey)
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(panel => panel.Title)
            .HasMaxLength(160)
            .IsRequired();

        builder.Property(panel => panel.Area)
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(panel => panel.State)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(panel => panel.PreviousState)
            .HasConversion<int>();

        builder.Property(panel => panel.ChangedBy)
            .HasMaxLength(PersistenceConventions.ClassificationLength)
            .IsRequired();

        builder.Property(panel => panel.Reason)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);
    }
}
