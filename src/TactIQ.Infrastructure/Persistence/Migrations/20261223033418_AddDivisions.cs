using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDivisions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Division",
                table: "Teams",
                type: "integer",
                nullable: false,
                // Every club and league saved before divisions is a top flight.
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "IsReserveTeam",
                table: "Teams",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Division",
                table: "Competitions",
                type: "integer",
                nullable: false,
                // Every club and league saved before divisions is a top flight.
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Division",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "IsReserveTeam",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "Division",
                table: "Competitions");
        }
    }
}
