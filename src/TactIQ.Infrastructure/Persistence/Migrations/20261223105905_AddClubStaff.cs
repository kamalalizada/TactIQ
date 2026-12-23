using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClubStaff : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FitnessStaff",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<decimal>(
                name: "LastLedgerStaff",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LedgerStaff",
                table: "Teams",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "MedicalStaff",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "YouthStaff",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FitnessStaff",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LastLedgerStaff",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LedgerStaff",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "MedicalStaff",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "YouthStaff",
                table: "Teams");
        }
    }
}
