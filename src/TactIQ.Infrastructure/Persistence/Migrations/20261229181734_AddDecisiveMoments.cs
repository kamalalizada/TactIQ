using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDecisiveMoments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // On for every save, the ones already started included: a manager
            // who would rather not play the moments turns them off in settings.
            migrationBuilder.AddColumn<bool>(
                name: "DecisiveMoments",
                table: "Seasons",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "MomentSounds",
                table: "Seasons",
                type: "boolean",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DecisiveMoments",
                table: "Seasons");

            migrationBuilder.DropColumn(
                name: "MomentSounds",
                table: "Seasons");
        }
    }
}
