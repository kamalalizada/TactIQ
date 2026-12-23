using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Gives every player a form (a weighted mean of recent match ratings) and a
    /// morale. Existing players start at the neutral marks, 6.5 and 65, the
    /// same values a new player is given in code.
    /// </summary>
    public partial class AddPlayerFormAndMorale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Form",
                table: "Players",
                type: "double precision",
                nullable: false,
                defaultValue: 6.5);

            migrationBuilder.AddColumn<int>(
                name: "Morale",
                table: "Players",
                type: "integer",
                nullable: false,
                defaultValue: 65);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Form",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "Morale",
                table: "Players");
        }
    }
}
