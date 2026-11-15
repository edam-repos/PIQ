using System.Reflection;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Models;

/// <summary>
/// Guards the WI-0002 acceptance criterion: the canonical contracts must align with the
/// PIQ 05 Canonical Opportunity Data Model (docs/overview/PIQ 05 Canonical Data Model.docx).
/// </summary>
public sealed class CanonicalModelAlignmentTests
{
    [Fact]
    public void CanonicalContracts_ExposeEveryPropertyDefinedByPIQ05()
    {
        var expected = new Dictionary<Type, string[]>
        {
            [typeof(OpportunityItem)] =
            [
                "OpportunityId", "Identity", "CompanyProfile", "IndustryProfile", "Thesis", "Metrics",
                "FinancialHistory", "ConsensusHistory", "MarketHistory", "Events", "News",
                "OptionContracts", "PerformanceHistory", "Expectations", "KnowledgeBase",
            ],
            [typeof(SecurityIdentity)] =
            [
                "Symbol", "CompanyName", "Exchange", "AssetType", "Sector", "Industry", "SubIndustry",
                "Country", "Currency", "IPODate", "IsActive",
            ],
            [typeof(CompanyProfile)] =
            [
                "BusinessDescription", "BusinessModel", "MissionStatement", "Products", "Services",
                "Competitors", "RevenueStreams", "StrategicAdvantages", "StrategicRisks",
            ],
            [typeof(IndustryProfile)] =
            [
                "Sector", "Industry", "IndustrySummary", "Trends", "Risks", "IndustryEvents",
            ],
            [typeof(FinancialPeriod)] =
            [
                "FinancialPeriodId", "PeriodEndDate", "FiscalQuarter", "FiscalYear", "Revenue",
                "GrossProfit", "GrossMarginPercent", "OperatingIncome", "NetIncome",
                "NetIncomeMarginPercent", "EPS", "RDExpense", "CapEx", "FreeCashFlow", "COGS",
                "GuidanceGrowthPercent",
            ],
            [typeof(SegmentPerformance)] =
            [
                "SegmentName", "Revenue", "GrowthPercent", "KeyDrivers", "NarrativeSummary",
            ],
            [typeof(ConsensusPeriod)] =
            [
                "ForecastPeriod", "AnalystCount", "RevenueEstimate", "RevenueLowEstimate",
                "RevenueHighEstimate", "EPSEstimate", "EPSLowEstimate", "EPSHighEstimate",
                "ActualRevenue", "ActualEPS", "RevenueSurprisePercent", "EPSSurprisePercent",
            ],
            [typeof(EarningsIntelligence)] =
            [
                "EarningsDate", "EPSEstimate", "EPSActual", "Difference", "SurprisePercent",
                "UpwardRevisions", "DownwardRevisions",
            ],
            [typeof(TradeBar)] =
            [
                "TradingDate", "Open", "High", "Low", "Close", "AdjustedClose", "Volume", "Dividend",
                "SplitRatio",
            ],
            [typeof(MarketStatistics)] =
            [
                "PreviousClose", "Open", "Bid", "Ask", "YearHigh", "YearLow", "MarketCap", "Beta",
                "PERatio", "EPS", "DividendYield", "TargetPrice",
            ],
            [typeof(OptionContract)] =
            [
                "ContractId", "OptionType", "Strike", "ExpirationDate", "Bid", "Ask", "LastPrice",
                "Volume", "OpenInterest", "ImpliedVolatility", "Delta", "Gamma", "Theta", "Vega", "Rho",
            ],
            [typeof(InvestmentThesis)] =
            [
                "ThesisId", "ThesisStatement", "ConfidenceScore", "PredictabilityScore",
                "ThesisHealthScore", "Assumptions", "Risks", "Catalysts",

                // WAVE-1.3 extensions: the lifecycle state and the human-review flag the framework needed to
                // exist somewhere (DEC-026, DEC-027). PIQ 05 defines the sequence; it does not name the column.
                "LifecycleState", "RequiresHumanReview", "LastHealthAssessmentAt",
            ],
            [typeof(CorporateEvent)] =
            [
                "EventDate", "EventType", "Title", "Summary", "ImpactClassification",
                "ConfidenceImpact", "RiskImpact", "ExpectationImpact",
            ],
            [typeof(NewsItem)] =
            [
                "PublishedDate", "Source", "Headline", "Summary", "Sentiment", "Category",
            ],
            [typeof(ExpectationRecord)] =
            [
                "CreatedDate", "ExpectationType", "ExpectedValue", "ActualValue", "Variance", "Status",
            ],
            [typeof(PerformanceRecord)] =
            [
                "MeasurementDate", "CapitalGainReturn", "PremiumIncomeReturn", "DividendReturn",
                "TotalReturn", "SharpeRatio", "MaxDrawdown",
            ],
            [typeof(KnowledgeArtifact)] =
            [
                "ArtifactId", "ArtifactType", "Source", "Title", "Content", "CreatedDate",
                "RelevanceCategory",
            ],
            [typeof(OpportunityMetrics)] =
            [
                "OpportunityScore", "RiskScore", "ConfidenceScore", "PredictabilityScore",
                "ThesisHealthScore", "KnowledgeCompletenessScore", "EventSensitivityScore",
                "PortfolioImpactScore",
            ],
        };

        var failures = new List<string>();

        foreach (var (type, propertyNames) in expected)
        {
            var actual = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Select(property => property.Name)
                .ToHashSet(StringComparer.Ordinal);

            var missing = propertyNames.Where(name => !actual.Contains(name)).ToArray();
            if (missing.Length > 0)
            {
                failures.Add($"{type.Name} is missing: {string.Join(", ", missing)}");
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void OpportunityItem_AggregatesTheCanonicalDomainCollections()
    {
        var opportunity = new OpportunityItem();

        Assert.NotNull(opportunity.Identity);
        Assert.NotNull(opportunity.CompanyProfile);
        Assert.NotNull(opportunity.IndustryProfile);
        Assert.NotNull(opportunity.Thesis);
        Assert.NotNull(opportunity.Metrics);
        Assert.Empty(opportunity.FinancialHistory);
        Assert.Empty(opportunity.ConsensusHistory);
        Assert.Empty(opportunity.MarketHistory);
        Assert.Empty(opportunity.Events);
        Assert.Empty(opportunity.News);
        Assert.Empty(opportunity.OptionContracts);
        Assert.Empty(opportunity.PerformanceHistory);
        Assert.Empty(opportunity.Expectations);
        Assert.Empty(opportunity.KnowledgeBase);
    }

    [Fact]
    public void CanonicalContracts_SeparateFactsFromExpectations()
    {
        // Facts (reported actuals) and expectations (forecasts/estimates) live on distinct contracts so
        // expectation governance can measure variance on realization.
        Assert.NotNull(typeof(FinancialPeriod).GetProperty("Revenue"));
        Assert.NotNull(typeof(ConsensusPeriod).GetProperty("RevenueEstimate"));
        Assert.NotNull(typeof(ConsensusPeriod).GetProperty("ActualRevenue"));
        Assert.NotNull(typeof(ExpectationRecord).GetProperty("ExpectedValue"));
        Assert.NotNull(typeof(ExpectationRecord).GetProperty("Variance"));
    }
}
