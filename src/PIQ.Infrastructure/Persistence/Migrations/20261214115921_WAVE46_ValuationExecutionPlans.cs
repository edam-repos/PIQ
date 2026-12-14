using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WAVE46_ValuationExecutionPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ValuationExecutionPlans",
                columns: table => new
                {
                    PlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssumptionSetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssumptionSetVersion = table.Column<int>(type: "int", nullable: false),
                    WeightedValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    MarginOfSafety = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    LastClose = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    LastSession = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Shape = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    TranchesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InstalmentAmount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    InstalmentCadence = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    InstalmentCount = table.Column<int>(type: "int", nullable: true),
                    NotAnOrderStatement = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    Rationale = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    Author = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValuationExecutionPlans", x => x.PlanId);
                    table.ForeignKey(
                        name: "FK_ValuationExecutionPlans_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ValuationExecutionPlans_Assessment",
                table: "ValuationExecutionPlans",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ValuationExecutionPlans_Opportunity_RecordedAt",
                table: "ValuationExecutionPlans",
                columns: new[] { "OpportunityId", "RecordedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ValuationExecutionPlans");
        }
    }
}
