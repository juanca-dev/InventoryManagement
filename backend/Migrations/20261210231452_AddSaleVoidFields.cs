using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryDB.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleVoidFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsVoided",
                table: "Movements",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "VoidReason",
                table: "Movements",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VoidedAt",
                table: "Movements",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VoidedByUserId",
                table: "Movements",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsVoided",
                table: "Movements");

            migrationBuilder.DropColumn(
                name: "VoidReason",
                table: "Movements");

            migrationBuilder.DropColumn(
                name: "VoidedAt",
                table: "Movements");

            migrationBuilder.DropColumn(
                name: "VoidedByUserId",
                table: "Movements");
        }
    }
}
