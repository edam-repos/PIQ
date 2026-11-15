using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps daily market data and options intelligence (PIQ 05, Domains 8 and 10).
/// </summary>
public sealed class TradeBarConfiguration : IEntityTypeConfiguration<TradeBar>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TradeBar> builder)
    {
        builder.ToTable("TradeBars");

        builder.Property<Guid>("Id").ValueGeneratedOnAdd();
        builder.HasKey("Id");

        builder.HasOne<OpportunityItem>()
            .WithMany(opportunity => opportunity.MarketHistory)
            .HasForeignKey("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // One bar per trading day per opportunity; also serves the IPO-to-present chart queries.
        builder.HasIndex("OpportunityId", nameof(TradeBar.TradingDate)).IsUnique();
        builder.HasIndex(nameof(TradeBar.TradingDate));

        builder.Metadata.ApplyDefaultDecimalPrecision();

        foreach (var property in builder.Metadata.GetProperties())
        {
            if (property.Name == nameof(TradeBar.SplitRatio))
            {
                property.SetPrecision(PersistenceConventions.RatioPrecision);
                property.SetScale(PersistenceConventions.RatioScale);
            }
        }
    }
}

/// <summary>
/// Maps options intelligence contracts (PIQ 05, Domain 10). The provider contract identifier is a
/// natural key, so it is unique per opportunity rather than a primary key.
/// </summary>
public sealed class OptionContractConfiguration : IEntityTypeConfiguration<OptionContract>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OptionContract> builder)
    {
        builder.ToTable("OptionContracts");

        builder.Property<Guid>("Id").ValueGeneratedOnAdd();
        builder.HasKey("Id");

        builder.Property(contract => contract.ContractId)
            .HasMaxLength(PersistenceConventions.DefaultStringLength);
        builder.Property(contract => contract.OptionType)
            .HasMaxLength(PersistenceConventions.ShortCodeLength);

        builder.HasOne<OpportunityItem>()
            .WithMany(opportunity => opportunity.OptionContracts)
            .HasForeignKey("OpportunityId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex("OpportunityId", nameof(OptionContract.ContractId)).IsUnique();
        builder.HasIndex("OpportunityId", nameof(OptionContract.ExpirationDate));

        builder.Metadata.ApplyDefaultDecimalPrecision();

        // Greeks, implied volatility and prices are ratios/sensitivities and need extra scale.
        foreach (var property in builder.Metadata.GetProperties())
        {
            if (property.Name is nameof(OptionContract.ImpliedVolatility) or nameof(OptionContract.Delta)
                or nameof(OptionContract.Gamma) or nameof(OptionContract.Theta) or nameof(OptionContract.Vega)
                or nameof(OptionContract.Rho))
            {
                property.SetPrecision(PersistenceConventions.RatioPrecision);
                property.SetScale(PersistenceConventions.RatioScale);
            }
        }

        builder.Metadata.ApplyDefaultStringLength();
    }
}
