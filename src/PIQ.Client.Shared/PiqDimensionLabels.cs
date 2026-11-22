using PIQ.Domain.Analytics;

namespace PIQ.Client.Shared;

/// <summary>
/// The seven MOIF dimensions in words (<c>WI-0036</c> zone 4). The vocabulary lives here rather than in the radar's
/// markup so the axis caption, the gap list and any later surface name a dimension identically — one spelling of
/// "Technical confirmation", not three.
/// </summary>
public static class PiqDimensionLabels
{
    /// <summary>The dimension's full name.</summary>
    /// <param name="dimension">Dimension to name.</param>
    /// <returns>The full name the platform uses.</returns>
    public static string Label(MoifDimension dimension) => dimension switch
    {
        MoifDimension.MarketStructure => "Market structure",
        MoifDimension.SecurityStrength => "Security strength",
        MoifDimension.TechnicalConfirmation => "Technical confirmation",
        MoifDimension.ContractQuality => "Contract quality",
        MoifDimension.RiskReward => "Risk / reward",
        MoifDimension.HistoricalAnalogue => "Historical analogue",
        MoifDimension.ThesisIntegrity => "Thesis integrity",
        _ => dimension.ToString(),
    };

    /// <summary>The dimension's short name, for an axis caption where the full one would not fit.</summary>
    /// <param name="dimension">Dimension to name.</param>
    /// <returns>A one- or two-word caption.</returns>
    public static string ShortLabel(MoifDimension dimension) => dimension switch
    {
        MoifDimension.MarketStructure => "Market",
        MoifDimension.SecurityStrength => "Security",
        MoifDimension.TechnicalConfirmation => "Technical",
        MoifDimension.ContractQuality => "Contract",
        MoifDimension.RiskReward => "Risk / reward",
        MoifDimension.HistoricalAnalogue => "Analogue",
        MoifDimension.ThesisIntegrity => "Thesis",
        _ => dimension.ToString(),
    };
}
