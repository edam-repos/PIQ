using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Wave12ConnectorIngestion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConnectorIngestionRuns",
                columns: table => new
                {
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProviderId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Dataset = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    JobId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ItemCount = table.Column<int>(type: "int", nullable: false),
                    CanonicalRowsWritten = table.Column<int>(type: "int", nullable: false),
                    SearchDocumentsWritten = table.Column<int>(type: "int", nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConnectorIngestionRuns", x => x.RunId);
                    table.ForeignKey(
                        name: "FK_ConnectorIngestionRuns_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "OpportunityId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ConnectorIngestionRecords",
                columns: table => new
                {
                    RecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProviderId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Feed = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    TermsVersion = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Fingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    NaturalKey = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RetrievedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CatalogPath = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConnectorIngestionRecords", x => x.RecordId);
                    table.ForeignKey(
                        name: "FK_ConnectorIngestionRecords_ConnectorIngestionRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "ConnectorIngestionRuns",
                        principalColumn: "RunId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConnectorIngestionRecords_Fingerprint",
                table: "ConnectorIngestionRecords",
                column: "Fingerprint",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConnectorIngestionRecords_OpportunityId_EffectiveDate",
                table: "ConnectorIngestionRecords",
                columns: new[] { "OpportunityId", "EffectiveDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ConnectorIngestionRecords_ProviderId_EntityType",
                table: "ConnectorIngestionRecords",
                columns: new[] { "ProviderId", "EntityType" });

            migrationBuilder.CreateIndex(
                name: "IX_ConnectorIngestionRecords_RunId",
                table: "ConnectorIngestionRecords",
                column: "RunId");

            migrationBuilder.CreateIndex(
                name: "IX_ConnectorIngestionRuns_Category_StartedAt",
                table: "ConnectorIngestionRuns",
                columns: new[] { "Category", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ConnectorIngestionRuns_OpportunityId",
                table: "ConnectorIngestionRuns",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_ConnectorIngestionRuns_ProviderId_StartedAt",
                table: "ConnectorIngestionRuns",
                columns: new[] { "ProviderId", "StartedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConnectorIngestionRecords");

            migrationBuilder.DropTable(
                name: "ConnectorIngestionRuns");
        }
    }
}
