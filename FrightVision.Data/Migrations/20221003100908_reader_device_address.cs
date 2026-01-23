using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FrightVision.Data.Migrations
{
    public partial class reader_device_address : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "DeviceAddress",
                table: "ReaderConfiguration",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeviceAddress",
                table: "ReaderConfiguration");
        }
    }
}
