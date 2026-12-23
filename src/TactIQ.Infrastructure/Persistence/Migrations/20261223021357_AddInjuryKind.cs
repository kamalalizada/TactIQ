using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    /// <summary>Gives every injury a kind: knock, muscle, ligament or fracture.</summary>
    public partial class AddInjuryKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Injury",
                table: "Players",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Players already out in an older save were hurt before injuries had
            // kinds; their spells are short, so they are taken for knocks.
            migrationBuilder.Sql("UPDATE \"Players\" SET \"Injury\" = 1 WHERE \"MatchesInjured\" > 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Injury",
                table: "Players");
        }
    }
}
