using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttendanceOrgSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmAttendanceRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmAttendanceRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmAttendanceRecords",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "HrmAttendancePunches",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HrmAttendancePunches",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "HrmAttendancePunches",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRecords_BranchId",
                table: "HrmAttendanceRecords",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRecords_DepartmentId",
                table: "HrmAttendanceRecords",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRecords_SectionId",
                table: "HrmAttendanceRecords",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRecords_TenantId_BranchId",
                table: "HrmAttendanceRecords",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRecords_TenantId_DepartmentId",
                table: "HrmAttendanceRecords",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceRecords_TenantId_SectionId",
                table: "HrmAttendanceRecords",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendancePunches_BranchId",
                table: "HrmAttendancePunches",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendancePunches_DepartmentId",
                table: "HrmAttendancePunches",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendancePunches_SectionId",
                table: "HrmAttendancePunches",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendancePunches_TenantId_BranchId",
                table: "HrmAttendancePunches",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendancePunches_TenantId_DepartmentId",
                table: "HrmAttendancePunches",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendancePunches_TenantId_SectionId",
                table: "HrmAttendancePunches",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendancePunches_Departments_DepartmentId",
                table: "HrmAttendancePunches",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendancePunches_HrmBranches_BranchId",
                table: "HrmAttendancePunches",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendancePunches_HrmSections_SectionId",
                table: "HrmAttendancePunches",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceRecords_Departments_DepartmentId",
                table: "HrmAttendanceRecords",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceRecords_HrmBranches_BranchId",
                table: "HrmAttendanceRecords",
                column: "BranchId",
                principalTable: "HrmBranches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_HrmAttendanceRecords_HrmSections_SectionId",
                table: "HrmAttendanceRecords",
                column: "SectionId",
                principalTable: "HrmSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendancePunches_Departments_DepartmentId",
                table: "HrmAttendancePunches");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendancePunches_HrmBranches_BranchId",
                table: "HrmAttendancePunches");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendancePunches_HrmSections_SectionId",
                table: "HrmAttendancePunches");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceRecords_Departments_DepartmentId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceRecords_HrmBranches_BranchId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_HrmAttendanceRecords_HrmSections_SectionId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRecords_BranchId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRecords_DepartmentId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRecords_SectionId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRecords_TenantId_BranchId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRecords_TenantId_DepartmentId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendanceRecords_TenantId_SectionId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendancePunches_BranchId",
                table: "HrmAttendancePunches");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendancePunches_DepartmentId",
                table: "HrmAttendancePunches");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendancePunches_SectionId",
                table: "HrmAttendancePunches");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendancePunches_TenantId_BranchId",
                table: "HrmAttendancePunches");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendancePunches_TenantId_DepartmentId",
                table: "HrmAttendancePunches");

            migrationBuilder.DropIndex(
                name: "IX_HrmAttendancePunches_TenantId_SectionId",
                table: "HrmAttendancePunches");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmAttendanceRecords");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "HrmAttendancePunches");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HrmAttendancePunches");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "HrmAttendancePunches");
        }
    }
}
