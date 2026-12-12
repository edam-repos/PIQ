using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WAVE42_StatementBalanceFacts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CashAndEquivalents",
                table: "FinancialPeriods",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DepreciationAndAmortization",
                table: "FinancialPeriods",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DividendsPerShare",
                table: "FinancialPeriods",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SharesOutstanding",
                table: "FinancialPeriods",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalAssets",
                table: "FinancialPeriods",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalDebt",
                table: "FinancialPeriods",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalLiabilities",
                table: "FinancialPeriods",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CashAndEquivalents",
                table: "FinancialPeriods");

            migrationBuilder.DropColumn(
                name: "DepreciationAndAmortization",
                table: "FinancialPeriods");

            migrationBuilder.DropColumn(
                name: "DividendsPerShare",
                table: "FinancialPeriods");

            migrationBuilder.DropColumn(
                name: "SharesOutstanding",
                table: "FinancialPeriods");

            migrationBuilder.DropColumn(
                name: "TotalAssets",
                table: "FinancialPeriods");

            migrationBuilder.DropColumn(
                name: "TotalDebt",
                table: "FinancialPeriods");

            migrationBuilder.DropColumn(
                name: "TotalLiabilities",
                table: "FinancialPeriods");
        }
    }
}
