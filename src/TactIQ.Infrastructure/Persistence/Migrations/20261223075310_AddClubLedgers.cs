using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClubLedgers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "LastLedgerBoardGrants",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LastLedgerBuilding",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LastLedgerGate",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LastLedgerIncome",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LastLedgerPrizes",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LastLedgerPurchases",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LastLedgerSales",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LastLedgerScouting",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LastLedgerWages",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LedgerBoardGrants",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LedgerBuilding",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LedgerGate",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LedgerIncome",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LedgerPrizes",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LedgerPurchases",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LedgerSales",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LedgerScouting",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LedgerWages",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastLedgerBoardGrants",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LastLedgerBuilding",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LastLedgerGate",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LastLedgerIncome",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LastLedgerPrizes",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LastLedgerPurchases",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LastLedgerSales",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LastLedgerScouting",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LastLedgerWages",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LedgerBoardGrants",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LedgerBuilding",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LedgerGate",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LedgerIncome",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LedgerPrizes",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LedgerPurchases",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LedgerSales",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LedgerScouting",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LedgerWages",
                table: "Teams");
        }
    }
}
