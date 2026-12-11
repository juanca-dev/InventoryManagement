using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryDB.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddStoreEnhancements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CostPrice",
                table: "Products",
                type: "decimal(10,2)",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ProductId",
                table: "MovementDetails",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "MovementDetails",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitCost",
                table: "MovementDetails",
                type: "decimal(10,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Occasion",
                table: "GalleryItems",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "StartingPrice",
                table: "GalleryItems",
                type: "decimal(10,2)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DueDate",
                table: "CustomOrders",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CostPrice",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "MovementDetails");

            migrationBuilder.DropColumn(
                name: "UnitCost",
                table: "MovementDetails");

            migrationBuilder.DropColumn(
                name: "Occasion",
                table: "GalleryItems");

            migrationBuilder.DropColumn(
                name: "StartingPrice",
                table: "GalleryItems");

            migrationBuilder.DropColumn(
                name: "DueDate",
                table: "CustomOrders");

            migrationBuilder.AlterColumn<int>(
                name: "ProductId",
                table: "MovementDetails",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
