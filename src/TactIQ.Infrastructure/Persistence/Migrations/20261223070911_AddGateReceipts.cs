using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGateReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "GateReceipts",
                table: "Matches",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            // Matches already played in an existing save were paid in the old
            // weekly income; marking them paid stops the next week paying
            // their gates all at once.
            migrationBuilder.Sql(@"UPDATE ""Matches"" SET ""GateReceipts"" = 0 WHERE ""IsPlayed"";");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GateReceipts",
                table: "Matches");
        }
    }
}
