using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemovePreMatchPress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PreMatchPressMatchId",
                table: "Seasons");

            migrationBuilder.DropColumn(
                name: "PreMatchPressTone",
                table: "Seasons");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PreMatchPressMatchId",
                table: "Seasons",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PreMatchPressTone",
                table: "Seasons",
                type: "integer",
                nullable: true);
        }
    }
}
