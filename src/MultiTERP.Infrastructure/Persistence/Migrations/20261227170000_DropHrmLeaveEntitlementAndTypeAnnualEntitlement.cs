using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropHrmLeaveEntitlementAndTypeAnnualEntitlement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HrmLeaveEntitlements");

            migrationBuilder.DropColumn(
                name: "AnnualEntitlementDays",
                table: "HrmLeaveTypes");

            migrationBuilder.Sql("DELETE FROM [RolePermissions] WHERE [PageKey] = N'HRM.LeaveEntitlement';");
            migrationBuilder.Sql("DELETE FROM [UserPermissions] WHERE [PageKey] = N'HRM.LeaveEntitlement';");
            migrationBuilder.Sql("DELETE FROM [TenantPages] WHERE [PageKey] = N'HRM.LeaveEntitlement';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AnnualEntitlementDays",
                table: "HrmLeaveTypes",
                type: "decimal(8,2)",
                precision: 8,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "HrmLeaveEntitlements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeaveTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeaveYear = table.Column<int>(type: "int", nullable: false),
                    EntitledDays = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrmLeaveEntitlements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmLeaveEntitlements_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmLeaveEntitlements_HrmLeaveTypes_LeaveTypeId",
                        column: x => x.LeaveTypeId,
                        principalTable: "HrmLeaveTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmLeaveEntitlements_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_HrmLeaveEntitlements_HrmBranches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "HrmBranches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_HrmLeaveEntitlements_HrmSections_SectionId",
                        column: x => x.SectionId,
                        principalTable: "HrmSections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_BranchId",
                table: "HrmLeaveEntitlements",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_DepartmentId",
                table: "HrmLeaveEntitlements",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_EmployeeId",
                table: "HrmLeaveEntitlements",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_LeaveTypeId",
                table: "HrmLeaveEntitlements",
                column: "LeaveTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_SectionId",
                table: "HrmLeaveEntitlements",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_TenantId_BranchId",
                table: "HrmLeaveEntitlements",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_TenantId_DepartmentId",
                table: "HrmLeaveEntitlements",
                columns: new[] { "TenantId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_TenantId_LeaveYear",
                table: "HrmLeaveEntitlements",
                columns: new[] { "TenantId", "LeaveYear" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_TenantId_SectionId",
                table: "HrmLeaveEntitlements",
                columns: new[] { "TenantId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveEntitlements_TenantId_EmployeeId_LeaveTypeId_LeaveYear",
                table: "HrmLeaveEntitlements",
                columns: new[] { "TenantId", "EmployeeId", "LeaveTypeId", "LeaveYear" },
                unique: true,
                filter: "[IsDeleted] = 0");
        }
    }
}
