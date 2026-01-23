using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FrightVision.Data.Migrations
{
    public partial class remove_clip_constraints : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClipEntity_Recording_RecordingId",
                table: "ClipEntity");

            migrationBuilder.DropForeignKey(
                name: "FK_ClipEntity_Sessions_SessionId",
                table: "ClipEntity");

            migrationBuilder.DropIndex(
                name: "IX_Sessions_SessionCode",
                table: "Sessions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ClipEntity",
                table: "ClipEntity");

            migrationBuilder.RenameTable(
                name: "ClipEntity",
                newName: "Clips");

            migrationBuilder.RenameIndex(
                name: "IX_ClipEntity_SessionId",
                table: "Clips",
                newName: "IX_Clips_SessionId");

            migrationBuilder.RenameIndex(
                name: "IX_ClipEntity_RecordingId",
                table: "Clips",
                newName: "IX_Clips_RecordingId");

            migrationBuilder.AlterColumn<string>(
                name: "SessionCode",
                table: "Sessions",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Clips",
                table: "Clips",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Clips_Recording_RecordingId",
                table: "Clips",
                column: "RecordingId",
                principalTable: "Recording",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Clips_Sessions_SessionId",
                table: "Clips",
                column: "SessionId",
                principalTable: "Sessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clips_Recording_RecordingId",
                table: "Clips");

            migrationBuilder.DropForeignKey(
                name: "FK_Clips_Sessions_SessionId",
                table: "Clips");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Clips",
                table: "Clips");

            migrationBuilder.RenameTable(
                name: "Clips",
                newName: "ClipEntity");

            migrationBuilder.RenameIndex(
                name: "IX_Clips_SessionId",
                table: "ClipEntity",
                newName: "IX_ClipEntity_SessionId");

            migrationBuilder.RenameIndex(
                name: "IX_Clips_RecordingId",
                table: "ClipEntity",
                newName: "IX_ClipEntity_RecordingId");

            migrationBuilder.AlterColumn<string>(
                name: "SessionCode",
                table: "Sessions",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ClipEntity",
                table: "ClipEntity",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_SessionCode",
                table: "Sessions",
                column: "SessionCode",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ClipEntity_Recording_RecordingId",
                table: "ClipEntity",
                column: "RecordingId",
                principalTable: "Recording",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ClipEntity_Sessions_SessionId",
                table: "ClipEntity",
                column: "SessionId",
                principalTable: "Sessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
