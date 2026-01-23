using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FrightVision.Data.Migrations
{
    public partial class remove_recordings_from_clip : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clips_Recording_RecordingId",
                table: "Clips");

            migrationBuilder.DropIndex(
                name: "IX_Clips_RecordingId",
                table: "Clips");

            migrationBuilder.DropColumn(
                name: "RecordingId",
                table: "Clips");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RecordingId",
                table: "Clips",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Clips_RecordingId",
                table: "Clips",
                column: "RecordingId");

            migrationBuilder.AddForeignKey(
                name: "FK_Clips_Recording_RecordingId",
                table: "Clips",
                column: "RecordingId",
                principalTable: "Recording",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
