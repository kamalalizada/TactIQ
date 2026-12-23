using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLoans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsLoan",
                table: "Transfers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PlayersOnLoan",
                table: "Teams",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "LoanedFromTeamId",
                table: "Players",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SeasonAppearances",
                table: "Players",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsLoan",
                table: "Transfers");

            migrationBuilder.DropColumn(
                name: "PlayersOnLoan",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "LoanedFromTeamId",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "SeasonAppearances",
                table: "Players");
        }
    }
}
