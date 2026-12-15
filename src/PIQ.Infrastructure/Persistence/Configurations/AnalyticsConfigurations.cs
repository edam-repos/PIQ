using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;


/// <summary>
/// Maps the applied MOIF weight contracts (<c>WAVE-6.3</c>, <c>WI-0323</c>). The version is unique, so two applied sets cannot claim the
/// same name; the applied instant orders them, and the newest is the active contract.
/// </summary>
public sealed class ScoringWeightProfileConfiguration : IEntityTypeConfiguration<ScoringWeightProfile>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ScoringWeightProfile> builder)
    {
        builder.ToTable("ScoringWeightProfiles");

        builder.HasKey(profile => profile.ProfileId);

        builder.Property(profile => profile.Version).HasMaxLength(32).IsRequired();
        builder.Property(profile => profile.Label).HasMaxLength(128).IsRequired();
        builder.Property(profile => profile.Source).HasMaxLength(256).IsRequired();
        builder.Property(profile => profile.AppliedBy).HasMaxLength(128).IsRequired();
        builder.Property(profile => profile.Note).HasMaxLength(512).IsRequired();

        builder.HasIndex(profile => profile.Version).IsUnique();
        builder.HasIndex(profile => profile.AppliedAtUtc);

        // The seven weights are non-null decimals: declare the money-style precision explicitly, the nullable-decimal trap in reverse.
        foreach (var weight in new[]
                 {
                     nameof(ScoringWeightProfile.MarketStructureWeight),
                     nameof(ScoringWeightProfile.SecurityStrengthWeight),
                     nameof(ScoringWeightProfile.TechnicalConfirmationWeight),
                     nameof(ScoringWeightProfile.ContractQualityWeight),
                     nameof(ScoringWeightProfile.RiskRewardWeight),
                     nameof(ScoringWeightProfile.HistoricalAnalogueWeight),
                     nameof(ScoringWeightProfile.ThesisIntegrityWeight),
                 })
        {
            builder.Property(weight).HasPrecision(PersistenceConventions.MoneyPrecision, PersistenceConventions.MoneyScale);
        }
    }
}
