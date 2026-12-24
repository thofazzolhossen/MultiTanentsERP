using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOvertimeManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HrmOvertimeEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OvertimeDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OvertimeType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Minutes = table.Column<int>(type: "int", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PolicyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsCalculated = table.Column<bool>(type: "bit", nullable: false),
                    PayableMinutes = table.Column<int>(type: "int", nullable: false),
                    RateMultiplier = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CalculatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrmOvertimeEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmOvertimeEntries_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmOvertimeEntries_HrmOvertimePolicies_PolicyId",
                        column: x => x.PolicyId,
                        principalTable: "HrmOvertimePolicies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "HrmOvertimeRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OvertimeDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OvertimeType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    StartTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RequestedMinutes = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApprovedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApproverRemarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrmOvertimeRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmOvertimeRequests_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HrmOvertimeAdjustments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OvertimeEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OvertimeDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AdjustmentMinutes = table.Column<int>(type: "int", nullable: false),
                    PreviousMinutes = table.Column<int>(type: "int", nullable: false),
                    NewMinutes = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrmOvertimeAdjustments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmOvertimeAdjustments_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmOvertimeAdjustments_HrmOvertimeEntries_OvertimeEntryId",
                        column: x => x.OvertimeEntryId,
                        principalTable: "HrmOvertimeEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeAdjustments_EmployeeId",
                table: "HrmOvertimeAdjustments",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeAdjustments_OvertimeEntryId",
                table: "HrmOvertimeAdjustments",
                column: "OvertimeEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeAdjustments_TenantId_EmployeeId_OvertimeDate",
                table: "HrmOvertimeAdjustments",
                columns: new[] { "TenantId", "EmployeeId", "OvertimeDate" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeAdjustments_TenantId_OvertimeEntryId",
                table: "HrmOvertimeAdjustments",
                columns: new[] { "TenantId", "OvertimeEntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeEntries_EmployeeId",
                table: "HrmOvertimeEntries",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeEntries_PolicyId",
                table: "HrmOvertimeEntries",
                column: "PolicyId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeEntries_TenantId_EmployeeId_OvertimeDate",
                table: "HrmOvertimeEntries",
                columns: new[] { "TenantId", "EmployeeId", "OvertimeDate" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeEntries_TenantId_OvertimeDate",
                table: "HrmOvertimeEntries",
                columns: new[] { "TenantId", "OvertimeDate" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeRequests_EmployeeId",
                table: "HrmOvertimeRequests",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeRequests_TenantId_EmployeeId_OvertimeDate",
                table: "HrmOvertimeRequests",
                columns: new[] { "TenantId", "EmployeeId", "OvertimeDate" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmOvertimeRequests_TenantId_Status",
                table: "HrmOvertimeRequests",
                columns: new[] { "TenantId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HrmOvertimeAdjustments");

            migrationBuilder.DropTable(
                name: "HrmOvertimeRequests");

            migrationBuilder.DropTable(
                name: "HrmOvertimeEntries");
        }
    }
}
