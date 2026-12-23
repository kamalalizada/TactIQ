using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TactIQ.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTransferRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TransferRequestClubId",
                table: "Players",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WeeksUnhappy",
                table: "Players",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TransferRequestClubId",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "WeeksUnhappy",
                table: "Players");
        }
    }
}
