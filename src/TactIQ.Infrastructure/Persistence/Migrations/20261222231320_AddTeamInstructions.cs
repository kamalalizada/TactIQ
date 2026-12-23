using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTeamInstructions : Migration
    {
        /// <inheritdoc />
        /// <summary>Every existing club starts with all five instructions at Normal (1), which plays as before.</summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DefensiveLine",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Directness",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Pressing",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Tempo",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Width",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DefensiveLine",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "Directness",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "Pressing",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "Tempo",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "Width",
                table: "Teams");
        }
    }
}
