using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSeasonAwards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PlayerOfSeasonName",
                table: "SeasonRecords",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "PlayerOfSeasonRating",
                table: "SeasonRecords",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlayerOfSeasonTeamName",
                table: "SeasonRecords",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "YoungPlayerName",
                table: "SeasonRecords",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "YoungPlayerRating",
                table: "SeasonRecords",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "YoungPlayerTeamName",
                table: "SeasonRecords",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PlayerOfSeasonName",
                table: "SeasonRecords");

            migrationBuilder.DropColumn(
                name: "PlayerOfSeasonRating",
                table: "SeasonRecords");

            migrationBuilder.DropColumn(
                name: "PlayerOfSeasonTeamName",
                table: "SeasonRecords");

            migrationBuilder.DropColumn(
                name: "YoungPlayerName",
                table: "SeasonRecords");

            migrationBuilder.DropColumn(
                name: "YoungPlayerRating",
                table: "SeasonRecords");

            migrationBuilder.DropColumn(
                name: "YoungPlayerTeamName",
                table: "SeasonRecords");
        }
    }
}
