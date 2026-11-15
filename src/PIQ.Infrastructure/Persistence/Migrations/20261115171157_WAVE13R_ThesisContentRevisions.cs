using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WAVE13R_ThesisContentRevisions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ThesisContentRevisions",
                columns: table => new
                {
                    RevisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ThesisId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorPrincipalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StatementFingerprint = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    AssumptionsFingerprint = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RisksFingerprint = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CatalystsFingerprint = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ChangeSummary = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    AssumptionCount = table.Column<int>(type: "int", nullable: false),
                    RiskCount = table.Column<int>(type: "int", nullable: false),
                    CatalystCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThesisContentRevisions", x => x.RevisionId);
                    table.ForeignKey(
                        name: "FK_ThesisContentRevisions_InvestmentTheses_ThesisId",
                        column: x => x.ThesisId,
                        principalTable: "InvestmentTheses",
                        principalColumn: "ThesisId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ThesisContentRevisions_OpportunityId_OccurredAt",
                table: "ThesisContentRevisions",
                columns: new[] { "OpportunityId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ThesisContentRevisions_ThesisId_OccurredAt",
                table: "ThesisContentRevisions",
                columns: new[] { "ThesisId", "OccurredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ThesisContentRevisions");
        }
    }
}
