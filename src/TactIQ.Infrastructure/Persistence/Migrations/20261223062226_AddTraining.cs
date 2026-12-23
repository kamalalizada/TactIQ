using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTraining : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HeavyTrainingWeeks",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "LightTrainingWeeks",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Training",
                table: "Teams",
                type: "integer",
                nullable: false,
                // InstructionLevel.Normal: every existing club trains as before.
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HeavyTrainingWeeks",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LightTrainingWeeks",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "Training",
                table: "Teams");
        }
    }
}
