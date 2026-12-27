using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttendanceShiftLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ShiftCode",
                table: "HrmAttendanceRecords",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "ShiftEndTime",
                table: "HrmAttendanceRecords",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ShiftId",
                table: "HrmAttendanceRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ShiftName",
                table: "HrmAttendanceRecords",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "ShiftStartTime",
                table: "HrmAttendanceRecords",
                type: "time",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRecords_ShiftId",
                table: "HrmAttendanceRecords",
                column: "ShiftId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRecords_TenantId_ShiftId",
                table: "HrmAttendanceRecords",
                columns: new[] { "TenantId", "ShiftId" });

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceRecords_HrmShifts_ShiftId",
                table: "HrmAttendanceRecords",
                column: "ShiftId",
                principalTable: "HrmShifts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceRecords_HrmShifts_ShiftId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRecords_ShiftId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRecords_TenantId_ShiftId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropColumn(
                name: "ShiftCode",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropColumn(
                name: "ShiftEndTime",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropColumn(
                name: "ShiftId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropColumn(
                name: "ShiftName",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropColumn(
                name: "ShiftStartTime",
                table: "HrmAttendanceRecords");
        }
    }
}
