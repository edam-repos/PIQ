using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WAVE14_ExpectationAndEventIntelligence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EventRecalibrations",
                columns: table => new
                {
                    RecalibrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TriggerEventId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EventType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    EventTitle = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Classification = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Magnitude = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RequiresNotification = table.Column<bool>(type: "bit", nullable: false),
                    OpportunityAdjustment = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RiskAdjustment = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ConfidenceAdjustment = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ImpactedAssumptionCount = table.Column<int>(type: "int", nullable: false),
                    ImpactedAssumptionIdsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Rationale = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventRecalibrations", x => x.RecalibrationId);
                    table.ForeignKey(
                        name: "FK_EventRecalibrations_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExpectationScenarioAssessments",
                columns: table => new
                {
                    AssessmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsAssessable = table.Column<bool>(type: "bit", nullable: false),
                    Anchor = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Dispersion = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Bear = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Base = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Bull = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    RealisedVariancePercent = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ExpectationCount = table.Column<int>(type: "int", nullable: false),
                    ResolvedCount = table.Column<int>(type: "int", nullable: false),
                    EvidenceFingerprint = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Rationale = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CalculatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpectationScenarioAssessments", x => x.AssessmentId);
                    table.ForeignKey(
                        name: "FK_ExpectationScenarioAssessments_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserNotifications",
                columns: table => new
                {
                    NotificationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecalibrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReadAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserNotifications", x => x.NotificationId);
                    table.ForeignKey(
                        name: "FK_UserNotifications_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EventRecalibrations_OpportunityId_OccurredAt",
                table: "EventRecalibrations",
                columns: new[] { "OpportunityId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EventRecalibrations_TriggerEventId",
                table: "EventRecalibrations",
                column: "TriggerEventId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpectationScenarioAssessments_OpportunityId_CalculatedAt",
                table: "ExpectationScenarioAssessments",
                columns: new[] { "OpportunityId", "CalculatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_UserNotifications_IsRead_CreatedAt",
                table: "UserNotifications",
                columns: new[] { "IsRead", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_UserNotifications_OpportunityId",
                table: "UserNotifications",
                column: "OpportunityId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventRecalibrations");

            migrationBuilder.DropTable(
                name: "ExpectationScenarioAssessments");

            migrationBuilder.DropTable(
                name: "UserNotifications");
        }
    }
}
