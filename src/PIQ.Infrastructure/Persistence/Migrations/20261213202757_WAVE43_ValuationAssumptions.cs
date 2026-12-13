using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WAVE43_ValuationAssumptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ValuationAssumptionSets",
                columns: table => new
                {
                    AssumptionSetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Author = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    AuthoredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    HorizonYears = table.Column<int>(type: "int", nullable: false),
                    TerminalGrowthRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    MarginOfSafety = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    PreferredEquity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Intangibles = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PeerMultipleWeight = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    DiscountedCashFlowWeight = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    DividendDiscountWeight = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Fingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SupersededAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SupersededBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValuationAssumptionSets", x => x.AssumptionSetId);
                    table.ForeignKey(
                        name: "FK_ValuationAssumptionSets_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ValuationPeerReferences",
                columns: table => new
                {
                    PeerReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssumptionSetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Symbol = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Metric = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Multiple = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    AsOf = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Caveat = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValuationPeerReferences", x => x.PeerReferenceId);
                    table.ForeignKey(
                        name: "FK_ValuationPeerReferences_ValuationAssumptionSets_AssumptionSetId",
                        column: x => x.AssumptionSetId,
                        principalTable: "ValuationAssumptionSets",
                        principalColumn: "AssumptionSetId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ValuationScenarios",
                columns: table => new
                {
                    ValuationScenarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssumptionSetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Probability = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    GrowthRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    DiscountRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    PeerMultiple = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    DividendGrowthRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValuationScenarios", x => x.ValuationScenarioId);
                    table.ForeignKey(
                        name: "FK_ValuationScenarios_ValuationAssumptionSets_AssumptionSetId",
                        column: x => x.AssumptionSetId,
                        principalTable: "ValuationAssumptionSets",
                        principalColumn: "AssumptionSetId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ValuationAssumptionSets_Opportunity_Current",
                table: "ValuationAssumptionSets",
                column: "OpportunityId",
                unique: true,
                filter: "[SupersededAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ValuationAssumptionSets_Opportunity_Version",
                table: "ValuationAssumptionSets",
                columns: new[] { "OpportunityId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ValuationPeerReferences_Set_Symbol_Metric",
                table: "ValuationPeerReferences",
                columns: new[] { "AssumptionSetId", "Symbol", "Metric" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ValuationScenarios_Set_Kind",
                table: "ValuationScenarios",
                columns: new[] { "AssumptionSetId", "Kind" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ValuationPeerReferences");

            migrationBuilder.DropTable(
                name: "ValuationScenarios");

            migrationBuilder.DropTable(
                name: "ValuationAssumptionSets");
        }
    }
}
