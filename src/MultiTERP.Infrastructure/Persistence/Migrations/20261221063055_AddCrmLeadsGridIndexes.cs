using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCrmLeadsGridIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CrmLeads_TenantId_Name",
                table: "CrmLeads");

            migrationBuilder.CreateIndex(
                name: "IX_CrmLeads_Tenant_IsDeleted_CreationTime_Id",
                table: "CrmLeads",
                columns: new[] { "TenantId", "IsDeleted", "CreationTime", "Id" },
                descending: new[] { false, false, true, false });

            migrationBuilder.CreateIndex(
                name: "IX_CrmLeads_Tenant_IsDeleted_EstimatedBudget_Id",
                table: "CrmLeads",
                columns: new[] { "TenantId", "IsDeleted", "EstimatedBudget", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmLeads_Tenant_IsDeleted_Name_Id",
                table: "CrmLeads",
                columns: new[] { "TenantId", "IsDeleted", "Name", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmLeads_Tenant_IsDeleted_NextFollowUpDate_Id",
                table: "CrmLeads",
                columns: new[] { "TenantId", "IsDeleted", "NextFollowUpDate", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CrmLeads_Tenant_IsDeleted_CreationTime_Id",
                table: "CrmLeads");

            migrationBuilder.DropIndex(
                name: "IX_CrmLeads_Tenant_IsDeleted_EstimatedBudget_Id",
                table: "CrmLeads");

            migrationBuilder.DropIndex(
                name: "IX_CrmLeads_Tenant_IsDeleted_Name_Id",
                table: "CrmLeads");

            migrationBuilder.DropIndex(
                name: "IX_CrmLeads_Tenant_IsDeleted_NextFollowUpDate_Id",
                table: "CrmLeads");

            migrationBuilder.CreateIndex(
                name: "IX_CrmLeads_TenantId_Name",
                table: "CrmLeads",
                columns: new[] { "TenantId", "Name" });
        }
    }
}
