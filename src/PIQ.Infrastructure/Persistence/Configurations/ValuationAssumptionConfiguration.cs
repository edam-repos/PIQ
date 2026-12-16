using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the analyst's authored valuation parameters (<c>WAVE-4.3</c>, <c>WI-0243</c>, <c>DEC-179</c>): one row per version,
/// one current row per opportunity, and no path that edits a recorded version.
/// </summary>
/// <remarks>
/// Two indexes carry the versioning rule rather than trusting the service to remember it:
/// <list type="bullet">
/// <item><c>IX_ValuationAssumptionSets_Opportunity_Version</c> is unique, so a version ordinal is never reused;</item>
/// <item><c>IX_ValuationAssumptionSets_Opportunity_Current</c> is a <b>filtered</b> unique index on
/// <c>OpportunityId</c> where <c>SupersededAt IS NULL</c>, so a second "current" set for one opportunity is refused by the
/// database itself — the state cannot drift, whatever a future caller does.</item>
/// </list>
/// </remarks>
public sealed class ValuationAssumptionSetConfiguration : IEntityTypeConfiguration<ValuationAssumptionSet>
{
    /// <summary>Length of the fingerprint column: a SHA-256 digest written hexadecimally.</summary>
    public const int FingerprintLength = 64;

    /// <summary>Longest reason accepted for a version, matching the column.</summary>
    public const int ReasonLength = 256;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ValuationAssumptionSet> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ValuationAssumptionSets");
        builder.HasKey(set => set.AssumptionSetId);
        builder.Property(set => set.AssumptionSetId).ValueGeneratedNever();

        builder.HasOne<OpportunityItem>()
            .WithMany()
            .HasForeignKey(set => set.OpportunityId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(set => set.Author)
            .HasMaxLength(PersistenceConventions.ClassificationLength)
            .IsRequired();

        builder.Property(set => set.Reason)
            .HasMaxLength(ReasonLength)
            .IsRequired();

        builder.Property(set => set.Fingerprint)
            .HasMaxLength(FingerprintLength)
            .IsRequired();

        builder.Property(set => set.SupersededBy)
            .HasMaxLength(PersistenceConventions.ClassificationLength);

        // Rates and weights are fractions, so they take the platform's ratio scale; the two document-level terms are
        // monetary amounts and take the money scale. Both are declared explicitly: ApplyDefaultDecimalPrecision matches
        // typeof(decimal) only, and a declared precision is what the model test requires.
        builder.Property(set => set.TerminalGrowthRate)
            .HasPrecision(PersistenceConventions.RatioPrecision, PersistenceConventions.RatioScale);

        builder.Property(set => set.MarginOfSafety)
            .HasPrecision(PersistenceConventions.RatioPrecision, PersistenceConventions.RatioScale);

        builder.Property(set => set.PeerMultipleWeight)
            .HasPrecision(PersistenceConventions.RatioPrecision, PersistenceConventions.RatioScale);

        builder.Property(set => set.DiscountedCashFlowWeight)
            .HasPrecision(PersistenceConventions.RatioPrecision, PersistenceConventions.RatioScale);

        builder.Property(set => set.DividendDiscountWeight)
            .HasPrecision(PersistenceConventions.RatioPrecision, PersistenceConventions.RatioScale);

        builder.Property(set => set.PreferredEquity)
            .HasPrecision(PersistenceConventions.MoneyPrecision, PersistenceConventions.MoneyScale);

        builder.Property(set => set.Intangibles)
            .HasPrecision(PersistenceConventions.MoneyPrecision, PersistenceConventions.MoneyScale);

        // WAVE-6.14 (WI-0341, DEC-198): a provisional default is marked, never mistaken for an analyst's set. Existing sets were
        // analyst-authored, so the column defaults to false.
        builder.Property(set => set.IsPlatformDefault)
            .HasDefaultValue(false)
            .IsRequired();

        builder.HasIndex(set => new { set.OpportunityId, set.Version })
            .IsUnique()
            .HasDatabaseName("IX_ValuationAssumptionSets_Opportunity_Version");

        builder.HasIndex(set => set.OpportunityId)
            .IsUnique()
            .HasFilter("[SupersededAt] IS NULL")
            .HasDatabaseName("IX_ValuationAssumptionSets_Opportunity_Current");

        builder.HasMany(set => set.Scenarios)
            .WithOne()
            .HasForeignKey(scenario => scenario.AssumptionSetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(set => set.Peers)
            .WithOne()
            .HasForeignKey(peer => peer.AssumptionSetId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>
/// Maps one authored scenario (<c>WAVE-4.3</c>): its kind stored as its <b>name</b> rather than its ordinal (<c>WI-0022</c>),
/// and one row per kind per set.
/// </summary>
public sealed class ValuationScenarioConfiguration : IEntityTypeConfiguration<ValuationScenario>
{
    /// <summary>Length of the kind column, which carries <c>Bear</c>, <c>Base</c> or <c>Bull</c>.</summary>
    public const int KindLength = 16;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ValuationScenario> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ValuationScenarios");
        builder.HasKey(scenario => scenario.ValuationScenarioId);
        builder.Property(scenario => scenario.ValuationScenarioId).ValueGeneratedNever();

        builder.Property(scenario => scenario.Kind)
            .HasConversion<string>()
            .HasMaxLength(KindLength)
            .IsRequired();

        foreach (var rate in new[]
                 {
                     nameof(ValuationScenario.Probability),
                     nameof(ValuationScenario.GrowthRate),
                     nameof(ValuationScenario.DiscountRate),
                     nameof(ValuationScenario.PeerMultiple),
                     nameof(ValuationScenario.DividendGrowthRate),
                 })
        {
            builder.Property<decimal>(rate)
                .HasPrecision(PersistenceConventions.RatioPrecision, PersistenceConventions.RatioScale);
        }

        builder.HasIndex(scenario => new { scenario.AssumptionSetId, scenario.Kind })
            .IsUnique()
            .HasDatabaseName("IX_ValuationScenarios_Set_Kind");
    }
}

/// <summary>
/// Maps one authored peer reference (<c>WAVE-4.3</c>, <c>WI-0261</c>): a symbol and metric unique per set, the multiple, its
/// named source, the date it describes, and the caveat verbatim.
/// </summary>
public sealed class ValuationPeerReferenceConfiguration : IEntityTypeConfiguration<ValuationPeerReference>
{
    /// <summary>Length of the caveat column.</summary>
    public const int CaveatLength = 512;

    /// <summary>Length of the metric column, which carries <c>P/E</c> or <c>P/FFO</c>.</summary>
    public const int MetricLength = 16;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ValuationPeerReference> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ValuationPeerReferences");
        builder.HasKey(peer => peer.PeerReferenceId);
        builder.Property(peer => peer.PeerReferenceId).ValueGeneratedNever();

        builder.Property(peer => peer.Symbol)
            .HasMaxLength(PersistenceConventions.ShortCodeLength)
            .IsRequired();

        builder.Property(peer => peer.Metric)
            .HasMaxLength(MetricLength)
            .IsRequired();

        builder.Property(peer => peer.Multiple)
            .HasPrecision(PersistenceConventions.RatioPrecision, PersistenceConventions.RatioScale);

        builder.Property(peer => peer.Source)
            .HasMaxLength(PersistenceConventions.DefaultStringLength)
            .IsRequired();

        builder.Property(peer => peer.Caveat)
            .HasMaxLength(CaveatLength);

        builder.HasIndex(peer => new { peer.AssumptionSetId, peer.Symbol, peer.Metric })
            .IsUnique()
            .HasDatabaseName("IX_ValuationPeerReferences_Set_Symbol_Metric");
    }
}
