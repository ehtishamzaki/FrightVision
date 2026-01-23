using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FrightVision.Data.Migrations
{
    public partial class scene_leadinouts : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LeadIn",
                table: "Scene",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "LeadOut",
                table: "Scene",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LeadIn",
                table: "Scene");

            migrationBuilder.DropColumn(
                name: "LeadOut",
                table: "Scene");
        }
    }
}
