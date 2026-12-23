using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHistoryDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "SeasonRecords",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TopScorerGoals",
                table: "SeasonRecords",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TopScorerName",
                table: "SeasonRecords",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TopScorerTeamName",
                table: "SeasonRecords",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "SeasonRecords");

            migrationBuilder.DropColumn(
                name: "TopScorerGoals",
                table: "SeasonRecords");

            migrationBuilder.DropColumn(
                name: "TopScorerName",
                table: "SeasonRecords");

            migrationBuilder.DropColumn(
                name: "TopScorerTeamName",
                table: "SeasonRecords");
        }
    }
}
