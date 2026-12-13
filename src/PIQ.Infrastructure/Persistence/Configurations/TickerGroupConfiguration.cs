using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps a ticker group and its membership (<c>WAVE-4.15</c>, <c>WI-0270</c>): a name that is unique case-insensitively, a
/// state, an audit, and a membership that is unique per group and opportunity.
/// </summary>
public sealed class TickerGroupConfiguration : IEntityTypeConfiguration<TickerGroup>
{
    /// <summary>Longest group name the platform accepts.</summary>
    public const int NameLength = 64;

    /// <summary>Longest description the platform accepts.</summary>
    public const int DescriptionLength = 256;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TickerGroup> builder)
    {
        builder.ToTable("TickerGroups");
        builder.HasKey(group => group.GroupId);
        builder.Property(group => group.GroupId).ValueGeneratedNever();

        builder.Property(group => group.Name)
            .HasMaxLength(NameLength)
            .IsRequired();

        builder.Property(group => group.Description)
            .HasMaxLength(DescriptionLength);

        builder.Property(group => group.State)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(group => group.CreatedBy)
            .HasMaxLength(PersistenceConventions.ClassificationLength)
            .IsRequired();

        builder.Property(group => group.PreviousState)
            .HasConversion<int>();

        builder.Property(group => group.StateChangedBy)
            .HasMaxLength(PersistenceConventions.ClassificationLength);

        builder.Property(group => group.RetiredReason)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);

        // One name per store, case-insensitively: two groups called "Banks" are the same group with two spellings.
        builder.HasIndex(group => group.Name)
            .IsUnique()
            .HasDatabaseName("IX_TickerGroups_Name");

        builder.HasMany(group => group.Members)
            .WithOne()
            .HasForeignKey(member => member.GroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>
/// Maps one group membership (<c>WAVE-4.15</c>): unique per group and opportunity, so adding the same ticker twice is one
/// row rather than two.
/// </summary>
public sealed class TickerGroupMemberConfiguration : IEntityTypeConfiguration<TickerGroupMember>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TickerGroupMember> builder)
    {
        builder.ToTable("TickerGroupMembers");
        builder.HasKey(member => member.TickerGroupMemberId);
        builder.Property(member => member.TickerGroupMemberId).ValueGeneratedNever();

        builder.Property(member => member.AddedBy)
            .HasMaxLength(PersistenceConventions.ClassificationLength)
            .IsRequired();

        builder.HasIndex(member => new { member.GroupId, member.OpportunityId })
            .IsUnique()
            .HasDatabaseName("IX_TickerGroupMembers_Group_Opportunity");
    }
}
