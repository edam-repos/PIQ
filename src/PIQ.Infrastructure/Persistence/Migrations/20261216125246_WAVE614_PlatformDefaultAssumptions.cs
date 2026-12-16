using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WAVE614_PlatformDefaultAssumptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPlatformDefault",
                table: "ValuationAssumptionSets",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsPlatformDefault",
                table: "ValuationAssumptionSets");
        }
    }
}
