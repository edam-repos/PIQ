using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WAVE45_ValuationAssessments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ValuationAssessments",
                columns: table => new
                {
                    AssessmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssumptionSetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssumptionSetVersion = table.Column<int>(type: "int", nullable: false),
                    AssumptionSetFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    IsAssessable = table.Column<bool>(type: "bit", nullable: false),
                    BearComposite = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    BaseComposite = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    BullComposite = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    WeightedValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    ScenarioCount = table.Column<int>(type: "int", nullable: false),
                    ProbabilityMass = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    Dispersion = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    RangeLow = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    RangeHigh = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Disagreement = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    DisagreementPercent = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    BaseMethodCount = table.Column<int>(type: "int", nullable: false),
                    FloorPerShare = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    SpectrumJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EvidenceFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Rationale = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    Author = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CalculatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValuationAssessments", x => x.AssessmentId);
                    table.ForeignKey(
                        name: "FK_ValuationAssessments_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ValuationAssessments_AssumptionSet",
                table: "ValuationAssessments",
                column: "AssumptionSetId");

            migrationBuilder.CreateIndex(
                name: "IX_ValuationAssessments_Opportunity_CalculatedAt",
                table: "ValuationAssessments",
                columns: new[] { "OpportunityId", "CalculatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ValuationAssessments_Opportunity_Fingerprint",
                table: "ValuationAssessments",
                columns: new[] { "OpportunityId", "EvidenceFingerprint" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ValuationAssessments");
        }
    }
}
