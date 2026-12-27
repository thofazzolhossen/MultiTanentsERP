using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropHrmLateEarlyOutPolicies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HrmLateEarlyOutPolicies");

            migrationBuilder.Sql("DELETE FROM [RolePermissions] WHERE [PageKey] = N'HRM.LateEarlyOutPolicy';");
            migrationBuilder.Sql("DELETE FROM [UserPermissions] WHERE [PageKey] = N'HRM.LateEarlyOutPolicy';");
            migrationBuilder.Sql("DELETE FROM [TenantPages] WHERE [PageKey] = N'HRM.LateEarlyOutPolicy';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HrmLateEarlyOutPolicies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    LateAfterMinutes = table.Column<int>(type: "int", nullable: false),
                    EarlyOutBeforeMinutes = table.Column<int>(type: "int", nullable: false),
                    LateMarksForHalfDay = table.Column<int>(type: "int", nullable: false),
                    LateMarksForFullDay = table.Column<int>(type: "int", nullable: false),
                    EarlyOutMarksForHalfDay = table.Column<int>(type: "int", nullable: false),
                    EarlyOutMarksForFullDay = table.Column<int>(type: "int", nullable: false),
                    DeductionEnabled = table.Column<bool>(type: "bit", nullable: false),
                    EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_HrmLateEarlyOutPolicies", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HrmLateEarlyOutPolicies_TenantId_Code",
                table: "HrmLateEarlyOutPolicies",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HrmLateEarlyOutPolicies_TenantId_Name",
                table: "HrmLateEarlyOutPolicies",
                columns: new[] { "TenantId", "Name" });
        }
    }
}
