using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FrightVision.Data.Migrations
{
    public partial class rename_session_to_shift : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Events_Session_SessionId",
                table: "Events");

            migrationBuilder.DropForeignKey(
                name: "FK_Recording_Session_SessionId",
                table: "Recording");

            migrationBuilder.DropTable(
                name: "Session");

            migrationBuilder.RenameColumn(
                name: "SessionId",
                table: "Recording",
                newName: "ShiftsId");

            migrationBuilder.RenameIndex(
                name: "IX_Recording_SessionId",
                table: "Recording",
                newName: "IX_Recording_ShiftsId");

            migrationBuilder.RenameColumn(
                name: "SessionId",
                table: "Events",
                newName: "ShiftId");

            migrationBuilder.RenameIndex(
                name: "IX_Events_SessionId",
                table: "Events",
                newName: "IX_Events_ShiftId");

            migrationBuilder.AddColumn<int>(
                name: "ShiftId",
                table: "Recording",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Shift",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Created = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Ended = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OutlayId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Shift", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Shift_Outlays_OutlayId",
                        column: x => x.OutlayId,
                        principalTable: "Outlays",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Shift_OutlayId",
                table: "Shift",
                column: "OutlayId");

            migrationBuilder.AddForeignKey(
                name: "FK_Events_Shift_ShiftId",
                table: "Events",
                column: "ShiftId",
                principalTable: "Shift",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_Recording_Shift_ShiftsId",
                table: "Recording",
                column: "ShiftsId",
                principalTable: "Shift",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Events_Shift_ShiftId",
                table: "Events");

            migrationBuilder.DropForeignKey(
                name: "FK_Recording_Shift_ShiftsId",
                table: "Recording");

            migrationBuilder.DropTable(
                name: "Shift");

            migrationBuilder.DropColumn(
                name: "ShiftId",
                table: "Recording");

            migrationBuilder.RenameColumn(
                name: "ShiftsId",
                table: "Recording",
                newName: "SessionId");

            migrationBuilder.RenameIndex(
                name: "IX_Recording_ShiftsId",
                table: "Recording",
                newName: "IX_Recording_SessionId");

            migrationBuilder.RenameColumn(
                name: "ShiftId",
                table: "Events",
                newName: "SessionId");

            migrationBuilder.RenameIndex(
                name: "IX_Events_ShiftId",
                table: "Events",
                newName: "IX_Events_SessionId");

            migrationBuilder.CreateTable(
                name: "Session",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OutlayId = table.Column<int>(type: "int", nullable: false),
                    Created = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Ended = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Session", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Session_Outlays_OutlayId",
                        column: x => x.OutlayId,
                        principalTable: "Outlays",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Session_OutlayId",
                table: "Session",
                column: "OutlayId");

            migrationBuilder.AddForeignKey(
                name: "FK_Events_Session_SessionId",
                table: "Events",
                column: "SessionId",
                principalTable: "Session",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Recording_Session_SessionId",
                table: "Recording",
                column: "SessionId",
                principalTable: "Session",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
