using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FrightVision.Data.Migrations
{
    public partial class recording_field_name_correction : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Recording_Shift_ShiftsId",
                table: "Recording");

            migrationBuilder.DropIndex(
                name: "IX_Recording_ShiftsId",
                table: "Recording");

            migrationBuilder.DropColumn(
                name: "ShiftsId",
                table: "Recording");

            migrationBuilder.CreateIndex(
                name: "IX_Recording_ShiftId",
                table: "Recording",
                column: "ShiftId");

            migrationBuilder.AddForeignKey(
                name: "FK_Recording_Shift_ShiftId",
                table: "Recording",
                column: "ShiftId",
                principalTable: "Shift",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Recording_Shift_ShiftId",
                table: "Recording");

            migrationBuilder.DropIndex(
                name: "IX_Recording_ShiftId",
                table: "Recording");

            migrationBuilder.AddColumn<int>(
                name: "ShiftsId",
                table: "Recording",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Recording_ShiftsId",
                table: "Recording",
                column: "ShiftsId");

            migrationBuilder.AddForeignKey(
                name: "FK_Recording_Shift_ShiftsId",
                table: "Recording",
                column: "ShiftsId",
                principalTable: "Shift",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
