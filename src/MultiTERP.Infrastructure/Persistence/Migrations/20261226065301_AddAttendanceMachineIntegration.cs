using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttendanceMachineIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HrmAttendanceDeviceConnections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConnectionCodeHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ConnectionCodePrefix = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LastSeenAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastPunchAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastIpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_HrmAttendanceDeviceConnections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmAttendanceDeviceConnections_HrmAttendanceDevices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "HrmAttendanceDevices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HrmEmployeeBiometricMappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BiometricId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_HrmEmployeeBiometricMappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmEmployeeBiometricMappings_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceConnections_DeviceId",
                table: "HrmAttendanceDeviceConnections",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceConnections_TenantId_ConnectionCodeHash",
                table: "HrmAttendanceDeviceConnections",
                columns: new[] { "TenantId", "ConnectionCodeHash" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmAttendanceDeviceConnections_TenantId_DeviceId",
                table: "HrmAttendanceDeviceConnections",
                columns: new[] { "TenantId", "DeviceId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBiometricMappings_EmployeeId",
                table: "HrmEmployeeBiometricMappings",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBiometricMappings_TenantId_BiometricId",
                table: "HrmEmployeeBiometricMappings",
                columns: new[] { "TenantId", "BiometricId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBiometricMappings_TenantId_EmployeeId",
                table: "HrmEmployeeBiometricMappings",
                columns: new[] { "TenantId", "EmployeeId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HrmAttendanceDeviceConnections");

            migrationBuilder.DropTable(
                name: "HrmEmployeeBiometricMappings");
        }
    }
}
