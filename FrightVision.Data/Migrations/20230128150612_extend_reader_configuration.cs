using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FrightVision.Data.Migrations
{
    public partial class extend_reader_configuration : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AntennaPower",
                table: "ReaderConfiguration",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "BeepEnabled",
                table: "ReaderConfiguration",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "InventoryAlgorithm",
                table: "ReaderConfiguration",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "QValue",
                table: "ReaderConfiguration",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AntennaPower",
                table: "ReaderConfiguration");

            migrationBuilder.DropColumn(
                name: "BeepEnabled",
                table: "ReaderConfiguration");

            migrationBuilder.DropColumn(
                name: "InventoryAlgorithm",
                table: "ReaderConfiguration");

            migrationBuilder.DropColumn(
                name: "QValue",
                table: "ReaderConfiguration");
        }
    }
}
