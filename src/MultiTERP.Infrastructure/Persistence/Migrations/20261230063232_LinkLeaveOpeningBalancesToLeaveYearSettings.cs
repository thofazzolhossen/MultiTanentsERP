using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LinkLeaveOpeningBalancesToLeaveYearSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LeaveYearSettingId",
                table: "HrmLeaveOpeningBalances",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE lob
                SET lob.[LeaveYearSettingId] = lys.[Id]
                FROM [HrmLeaveOpeningBalances] AS lob
                INNER JOIN [HrmLeaveYearSettings] AS lys
                    ON lys.[TenantId] = lob.[TenantId]
                   AND lys.[Year] = lob.[LeaveYear]
                   AND lys.[IsDeleted] = 0
                WHERE lob.[IsDeleted] = 0
                  AND lob.[LeaveYearSettingId] IS NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_HrmLeaveOpeningBalances_LeaveYearSettingId",
                table: "HrmLeaveOpeningBalances",
                column: "LeaveYearSettingId");

            migrationBuilder.AddForeignKey(
                name: "FK_HrmLeaveOpeningBalances_HrmLeaveYearSettings_LeaveYearSettingId",
                table: "HrmLeaveOpeningBalances",
                column: "LeaveYearSettingId",
                principalTable: "HrmLeaveYearSettings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HrmLeaveOpeningBalances_HrmLeaveYearSettings_LeaveYearSettingId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropIndex(
                name: "IX_HrmLeaveOpeningBalances_LeaveYearSettingId",
                table: "HrmLeaveOpeningBalances");

            migrationBuilder.DropColumn(
                name: "LeaveYearSettingId",
                table: "HrmLeaveOpeningBalances");
        }
    }
}
