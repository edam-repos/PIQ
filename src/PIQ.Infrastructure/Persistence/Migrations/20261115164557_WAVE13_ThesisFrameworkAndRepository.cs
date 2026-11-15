using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WAVE13_ThesisFrameworkAndRepository : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastHealthAssessmentAt",
                table: "InvestmentTheses",
                type: "datetime2",
                nullable: true);

            // Every existing thesis was created by ingestion and has never moved, so Created is the truthful
            // default — not the empty string the scaffold proposes, which no enum value can read back.
            migrationBuilder.AddColumn<string>(
                name: "LifecycleState",
                table: "InvestmentTheses",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "Created");

            migrationBuilder.AddColumn<bool>(
                name: "RequiresHumanReview",
                table: "InvestmentTheses",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ThesisHealthAssessments",
                columns: table => new
                {
                    AssessmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ThesisId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ThesisHealthScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    IsAssessable = table.Column<bool>(type: "bit", nullable: false),
                    RequiresHumanReview = table.Column<bool>(type: "bit", nullable: false),
                    AssumptionCount = table.Column<int>(type: "int", nullable: false),
                    ValidatedCount = table.Column<int>(type: "int", nullable: false),
                    ChallengedCount = table.Column<int>(type: "int", nullable: false),
                    ContradictedCount = table.Column<int>(type: "int", nullable: false),
                    UnverifiedCount = table.Column<int>(type: "int", nullable: false),
                    EvidenceFingerprint = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Rationale = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AssessedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThesisHealthAssessments", x => x.AssessmentId);
                    table.ForeignKey(
                        name: "FK_ThesisHealthAssessments_InvestmentTheses_ThesisId",
                        column: x => x.ThesisId,
                        principalTable: "InvestmentTheses",
                        principalColumn: "ThesisId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ThesisLifecycleTransitions",
                columns: table => new
                {
                    TransitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ThesisId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromState = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ToState = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ActorPrincipalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThesisLifecycleTransitions", x => x.TransitionId);
                    table.ForeignKey(
                        name: "FK_ThesisLifecycleTransitions_InvestmentTheses_ThesisId",
                        column: x => x.ThesisId,
                        principalTable: "InvestmentTheses",
                        principalColumn: "ThesisId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InvestmentTheses_LifecycleState",
                table: "InvestmentTheses",
                column: "LifecycleState");

            migrationBuilder.CreateIndex(
                name: "IX_ThesisHealthAssessments_OpportunityId_AssessedAt",
                table: "ThesisHealthAssessments",
                columns: new[] { "OpportunityId", "AssessedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ThesisHealthAssessments_ThesisId_AssessedAt",
                table: "ThesisHealthAssessments",
                columns: new[] { "ThesisId", "AssessedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ThesisLifecycleTransitions_OpportunityId_OccurredAt",
                table: "ThesisLifecycleTransitions",
                columns: new[] { "OpportunityId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ThesisLifecycleTransitions_ThesisId_OccurredAt",
                table: "ThesisLifecycleTransitions",
                columns: new[] { "ThesisId", "OccurredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ThesisHealthAssessments");

            migrationBuilder.DropTable(
                name: "ThesisLifecycleTransitions");

            migrationBuilder.DropIndex(
                name: "IX_InvestmentTheses_LifecycleState",
                table: "InvestmentTheses");

            migrationBuilder.DropColumn(
                name: "LastHealthAssessmentAt",
                table: "InvestmentTheses");

            migrationBuilder.DropColumn(
                name: "LifecycleState",
                table: "InvestmentTheses");

            migrationBuilder.DropColumn(
                name: "RequiresHumanReview",
                table: "InvestmentTheses");
        }
    }
}
