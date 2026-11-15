using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Opportunities",
                columns: table => new
                {
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Opportunities", x => x.OpportunityId);
                });

            migrationBuilder.CreateTable(
                name: "CompanyProfiles",
                columns: table => new
                {
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BusinessDescription = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BusinessModel = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MissionStatement = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Competitors = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RevenueStreams = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StrategicAdvantages = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StrategicRisks = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyProfiles", x => x.OpportunityId);
                    table.ForeignKey(
                        name: "FK_CompanyProfiles_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ConsensusPeriods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ForecastPeriod = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AnalystCount = table.Column<int>(type: "int", nullable: false),
                    RevenueEstimate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RevenueLowEstimate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RevenueHighEstimate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    EPSEstimate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    EPSLowEstimate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    EPSHighEstimate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ActualRevenue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ActualEPS = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RevenueSurprisePercent = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    EPSSurprisePercent = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsensusPeriods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConsensusPeriods_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CorporateEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ImpactClassification = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ConfidenceImpact = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RiskImpact = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ExpectationImpact = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CorporateEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CorporateEvents_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EarningsIntelligence",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EarningsDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EPSEstimate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    EPSActual = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Difference = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    SurprisePercent = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UpwardRevisions = table.Column<int>(type: "int", nullable: false),
                    DownwardRevisions = table.Column<int>(type: "int", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EarningsIntelligence", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EarningsIntelligence_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExpectationRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpectationType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ExpectedValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ActualValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Variance = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpectationRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExpectationRecords_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FinancialPeriods",
                columns: table => new
                {
                    FinancialPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodEndDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FiscalQuarter = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    FiscalYear = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Revenue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    GrossProfit = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    GrossMarginPercent = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OperatingIncome = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    NetIncome = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    NetIncomeMarginPercent = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    EPS = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RDExpense = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CapEx = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    FreeCashFlow = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    COGS = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    GuidanceGrowthPercent = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinancialPeriods", x => x.FinancialPeriodId);
                    table.ForeignKey(
                        name: "FK_FinancialPeriods_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IndustryProfiles",
                columns: table => new
                {
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sector = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Industry = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    IndustrySummary = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IndustryProfiles", x => x.OpportunityId);
                    table.ForeignKey(
                        name: "FK_IndustryProfiles_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InvestmentTheses",
                columns: table => new
                {
                    ThesisId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ThesisStatement = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConfidenceScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PredictabilityScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ThesisHealthScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvestmentTheses", x => x.ThesisId);
                    table.ForeignKey(
                        name: "FK_InvestmentTheses_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KnowledgeArtifacts",
                columns: table => new
                {
                    ArtifactId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ArtifactType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RelevanceCategory = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeArtifacts", x => x.ArtifactId);
                    table.ForeignKey(
                        name: "FK_KnowledgeArtifacts_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MarketStatistics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousClose = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Open = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Bid = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Ask = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    YearHigh = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    YearLow = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    MarketCap = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Beta = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    PERatio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    EPS = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    DividendYield = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    TargetPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketStatistics", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MarketStatistics_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NewsItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PublishedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Headline = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Sentiment = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NewsItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NewsItems_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OpportunityMetrics",
                columns: table => new
                {
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RiskScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ConfidenceScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PredictabilityScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ThesisHealthScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    KnowledgeCompletenessScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    EventSensitivityScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PortfolioImpactScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpportunityMetrics", x => x.OpportunityId);
                    table.ForeignKey(
                        name: "FK_OpportunityMetrics_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OptionContracts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContractId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    OptionType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Strike = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ExpirationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Bid = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Ask = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    LastPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Volume = table.Column<long>(type: "bigint", nullable: false),
                    OpenInterest = table.Column<long>(type: "bigint", nullable: false),
                    ImpliedVolatility = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Delta = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Gamma = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Theta = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Vega = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Rho = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OptionContracts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OptionContracts_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PerformanceRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MeasurementDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CapitalGainReturn = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PremiumIncomeReturn = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    DividendReturn = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalReturn = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    SharpeRatio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    MaxDrawdown = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerformanceRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PerformanceRecords_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SecurityIdentities",
                columns: table => new
                {
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Symbol = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CompanyName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Exchange = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    AssetType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Sector = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Industry = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SubIndustry = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    IPODate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecurityIdentities", x => x.OpportunityId);
                    table.ForeignKey(
                        name: "FK_SecurityIdentities_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SegmentPerformances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SegmentName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Revenue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    GrowthPercent = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    KeyDrivers = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NarrativeSummary = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SegmentPerformances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SegmentPerformances_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TradeBars",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TradingDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Open = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    High = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Low = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Close = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    AdjustedClose = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Volume = table.Column<long>(type: "bigint", nullable: false),
                    Dividend = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    SplitRatio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TradeBars", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TradeBars_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompanyProducts",
                columns: table => new
                {
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RevenueSharePercent = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyProducts", x => new { x.OpportunityId, x.Id });
                    table.ForeignKey(
                        name: "FK_CompanyProducts_CompanyProfiles_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "CompanyProfiles",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompanyServices",
                columns: table => new
                {
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RevenueSharePercent = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyServices", x => new { x.OpportunityId, x.Id });
                    table.ForeignKey(
                        name: "FK_CompanyServices_CompanyProfiles_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "CompanyProfiles",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IndustryEvents",
                columns: table => new
                {
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ImpactClassification = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IndustryEvents", x => new { x.OpportunityId, x.Id });
                    table.ForeignKey(
                        name: "FK_IndustryEvents_IndustryProfiles_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "IndustryProfiles",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IndustryRisks",
                columns: table => new
                {
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Likelihood = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IndustryRisks", x => new { x.OpportunityId, x.Id });
                    table.ForeignKey(
                        name: "FK_IndustryRisks_IndustryProfiles_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "IndustryProfiles",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IndustryTrends",
                columns: table => new
                {
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Direction = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    TimeHorizon = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IndustryTrends", x => new { x.OpportunityId, x.Id });
                    table.ForeignKey(
                        name: "FK_IndustryTrends_IndustryProfiles_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "IndustryProfiles",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ThesisAssumptions",
                columns: table => new
                {
                    AssumptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ThesisId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Statement = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ValidationStatus = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ConfidenceScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    LastEvaluatedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThesisAssumptions", x => new { x.ThesisId, x.AssumptionId });
                    table.ForeignKey(
                        name: "FK_ThesisAssumptions_InvestmentTheses_ThesisId",
                        column: x => x.ThesisId,
                        principalTable: "InvestmentTheses",
                        principalColumn: "ThesisId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ThesisCatalysts",
                columns: table => new
                {
                    ThesisId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ExpectedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PotentialImpact = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThesisCatalysts", x => new { x.ThesisId, x.Id });
                    table.ForeignKey(
                        name: "FK_ThesisCatalysts_InvestmentTheses_ThesisId",
                        column: x => x.ThesisId,
                        principalTable: "InvestmentTheses",
                        principalColumn: "ThesisId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ThesisRiskFactors",
                columns: table => new
                {
                    ThesisId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ProbabilityPercent = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Mitigation = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThesisRiskFactors", x => new { x.ThesisId, x.Id });
                    table.ForeignKey(
                        name: "FK_ThesisRiskFactors_InvestmentTheses_ThesisId",
                        column: x => x.ThesisId,
                        principalTable: "InvestmentTheses",
                        principalColumn: "ThesisId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CompanyProducts_OpportunityId",
                table: "CompanyProducts",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyServices_OpportunityId",
                table: "CompanyServices",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_ConsensusPeriods_OpportunityId_ForecastPeriod",
                table: "ConsensusPeriods",
                columns: new[] { "OpportunityId", "ForecastPeriod" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CorporateEvents_ImpactClassification",
                table: "CorporateEvents",
                column: "ImpactClassification");

            migrationBuilder.CreateIndex(
                name: "IX_CorporateEvents_OpportunityId_EventDate",
                table: "CorporateEvents",
                columns: new[] { "OpportunityId", "EventDate" });

            migrationBuilder.CreateIndex(
                name: "IX_EarningsIntelligence_OpportunityId_EarningsDate",
                table: "EarningsIntelligence",
                columns: new[] { "OpportunityId", "EarningsDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExpectationRecords_OpportunityId_CreatedDate",
                table: "ExpectationRecords",
                columns: new[] { "OpportunityId", "CreatedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ExpectationRecords_Status",
                table: "ExpectationRecords",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialPeriods_OpportunityId_PeriodEndDate",
                table: "FinancialPeriods",
                columns: new[] { "OpportunityId", "PeriodEndDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IndustryEvents_OpportunityId_EventDate",
                table: "IndustryEvents",
                columns: new[] { "OpportunityId", "EventDate" });

            migrationBuilder.CreateIndex(
                name: "IX_IndustryProfiles_Sector",
                table: "IndustryProfiles",
                column: "Sector");

            migrationBuilder.CreateIndex(
                name: "IX_IndustryRisks_OpportunityId",
                table: "IndustryRisks",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_IndustryTrends_OpportunityId",
                table: "IndustryTrends",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_InvestmentTheses_OpportunityId",
                table: "InvestmentTheses",
                column: "OpportunityId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvestmentTheses_ThesisHealthScore",
                table: "InvestmentTheses",
                column: "ThesisHealthScore");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeArtifacts_ArtifactType",
                table: "KnowledgeArtifacts",
                column: "ArtifactType");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeArtifacts_OpportunityId_CreatedDate",
                table: "KnowledgeArtifacts",
                columns: new[] { "OpportunityId", "CreatedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_MarketStatistics_OpportunityId",
                table: "MarketStatistics",
                column: "OpportunityId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NewsItems_OpportunityId_PublishedDate",
                table: "NewsItems",
                columns: new[] { "OpportunityId", "PublishedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_NewsItems_Sentiment",
                table: "NewsItems",
                column: "Sentiment");

            migrationBuilder.CreateIndex(
                name: "IX_OptionContracts_OpportunityId_ContractId",
                table: "OptionContracts",
                columns: new[] { "OpportunityId", "ContractId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OptionContracts_OpportunityId_ExpirationDate",
                table: "OptionContracts",
                columns: new[] { "OpportunityId", "ExpirationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_PerformanceRecords_OpportunityId_MeasurementDate",
                table: "PerformanceRecords",
                columns: new[] { "OpportunityId", "MeasurementDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SecurityIdentities_Sector",
                table: "SecurityIdentities",
                column: "Sector");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityIdentities_Symbol",
                table: "SecurityIdentities",
                column: "Symbol",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SegmentPerformances_OpportunityId_SegmentName",
                table: "SegmentPerformances",
                columns: new[] { "OpportunityId", "SegmentName" });

            migrationBuilder.CreateIndex(
                name: "IX_ThesisAssumptions_ThesisId",
                table: "ThesisAssumptions",
                column: "ThesisId");

            migrationBuilder.CreateIndex(
                name: "IX_ThesisCatalysts_ExpectedDate",
                table: "ThesisCatalysts",
                column: "ExpectedDate");

            migrationBuilder.CreateIndex(
                name: "IX_ThesisCatalysts_ThesisId",
                table: "ThesisCatalysts",
                column: "ThesisId");

            migrationBuilder.CreateIndex(
                name: "IX_ThesisRiskFactors_ThesisId",
                table: "ThesisRiskFactors",
                column: "ThesisId");

            migrationBuilder.CreateIndex(
                name: "IX_TradeBars_OpportunityId_TradingDate",
                table: "TradeBars",
                columns: new[] { "OpportunityId", "TradingDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TradeBars_TradingDate",
                table: "TradeBars",
                column: "TradingDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompanyProducts");

            migrationBuilder.DropTable(
                name: "CompanyServices");

            migrationBuilder.DropTable(
                name: "ConsensusPeriods");

            migrationBuilder.DropTable(
                name: "CorporateEvents");

            migrationBuilder.DropTable(
                name: "EarningsIntelligence");

            migrationBuilder.DropTable(
                name: "ExpectationRecords");

            migrationBuilder.DropTable(
                name: "FinancialPeriods");

            migrationBuilder.DropTable(
                name: "IndustryEvents");

            migrationBuilder.DropTable(
                name: "IndustryRisks");

            migrationBuilder.DropTable(
                name: "IndustryTrends");

            migrationBuilder.DropTable(
                name: "KnowledgeArtifacts");

            migrationBuilder.DropTable(
                name: "MarketStatistics");

            migrationBuilder.DropTable(
                name: "NewsItems");

            migrationBuilder.DropTable(
                name: "OpportunityMetrics");

            migrationBuilder.DropTable(
                name: "OptionContracts");

            migrationBuilder.DropTable(
                name: "PerformanceRecords");

            migrationBuilder.DropTable(
                name: "SecurityIdentities");

            migrationBuilder.DropTable(
                name: "SegmentPerformances");

            migrationBuilder.DropTable(
                name: "ThesisAssumptions");

            migrationBuilder.DropTable(
                name: "ThesisCatalysts");

            migrationBuilder.DropTable(
                name: "ThesisRiskFactors");

            migrationBuilder.DropTable(
                name: "TradeBars");

            migrationBuilder.DropTable(
                name: "CompanyProfiles");

            migrationBuilder.DropTable(
                name: "IndustryProfiles");

            migrationBuilder.DropTable(
                name: "InvestmentTheses");

            migrationBuilder.DropTable(
                name: "Opportunities");
        }
    }
}
