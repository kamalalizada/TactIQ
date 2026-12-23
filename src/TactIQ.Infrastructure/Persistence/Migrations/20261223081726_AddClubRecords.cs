using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClubRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RecordBiggestWinAgainst",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RecordBiggestWinFor",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RecordBiggestWinOpponent",
                table: "Teams",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RecordBiggestWinYear",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RecordHeaviestDefeatAgainst",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RecordHeaviestDefeatFor",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RecordHeaviestDefeatOpponent",
                table: "Teams",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RecordHeaviestDefeatYear",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RecordTopScorerGoals",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RecordTopScorerName",
                table: "Teams",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RecordTopScorerYear",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RecordBiggestWinAgainst",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "RecordBiggestWinFor",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "RecordBiggestWinOpponent",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "RecordBiggestWinYear",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "RecordHeaviestDefeatAgainst",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "RecordHeaviestDefeatFor",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "RecordHeaviestDefeatOpponent",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "RecordHeaviestDefeatYear",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "RecordTopScorerGoals",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "RecordTopScorerName",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "RecordTopScorerYear",
                table: "Teams");
        }
    }
}
