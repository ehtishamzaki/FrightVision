using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FrightVision.Data.Migrations
{
    public partial class add_global_configuration : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "GlobalConfigurationId",
                table: "Outlays",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "GlobalConfiguration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttractionId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ClipGroupingBufferTime = table.Column<int>(type: "int", nullable: false),
                    ShowEpcInCapureApp = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GlobalConfiguration", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Outlays_GlobalConfigurationId",
                table: "Outlays",
                column: "GlobalConfigurationId");

            migrationBuilder.AddForeignKey(
                name: "FK_Outlays_GlobalConfiguration_GlobalConfigurationId",
                table: "Outlays",
                column: "GlobalConfigurationId",
                principalTable: "GlobalConfiguration",
                principalColumn: "Id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Outlays_GlobalConfiguration_GlobalConfigurationId",
                table: "Outlays");

            migrationBuilder.DropTable(
                name: "GlobalConfiguration");

            migrationBuilder.DropIndex(
                name: "IX_Outlays_GlobalConfigurationId",
                table: "Outlays");

            migrationBuilder.DropColumn(
                name: "GlobalConfigurationId",
                table: "Outlays");
        }
    }
}
