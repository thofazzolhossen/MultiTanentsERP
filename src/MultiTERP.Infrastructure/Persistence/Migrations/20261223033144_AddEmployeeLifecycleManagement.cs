using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeLifecycleManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HrmEmployeeNominees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Relationship = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    DateOfBirth = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Gender = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    NationalId = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SharePercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    PhotoPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_HrmEmployeeNominees", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmEmployeeNominees_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HrmEmployeePromotions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EffectiveDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FromDesignationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ToDesignationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FromJobGradeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ToJobGradeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PreviousSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    NewSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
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
                    table.PrimaryKey("PK_HrmEmployeePromotions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmEmployeePromotions_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HrmEmployeePromotions_HrmDesignations_FromDesignationId",
                        column: x => x.FromDesignationId,
                        principalTable: "HrmDesignations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HrmEmployeePromotions_HrmDesignations_ToDesignationId",
                        column: x => x.ToDesignationId,
                        principalTable: "HrmDesignations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HrmEmployeePromotions_HrmJobGrades_FromJobGradeId",
                        column: x => x.FromJobGradeId,
                        principalTable: "HrmJobGrades",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HrmEmployeePromotions_HrmJobGrades_ToJobGradeId",
                        column: x => x.ToJobGradeId,
                        principalTable: "HrmJobGrades",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "HrmEmployeeTerminations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TerminationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TerminationType = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsEligibleForRehire = table.Column<bool>(type: "bit", nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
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
                    table.PrimaryKey("PK_HrmEmployeeTerminations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmEmployeeTerminations_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HrmEmployeeTransfers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransferDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FromBranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ToBranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FromDepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ToDepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FromSectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ToSectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FromDesignationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ToDesignationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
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
                    table.PrimaryKey("PK_HrmEmployeeTransfers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmEmployeeTransfers_Departments_FromDepartmentId",
                        column: x => x.FromDepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HrmEmployeeTransfers_Departments_ToDepartmentId",
                        column: x => x.ToDepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HrmEmployeeTransfers_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HrmEmployeeTransfers_HrmBranches_FromBranchId",
                        column: x => x.FromBranchId,
                        principalTable: "HrmBranches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HrmEmployeeTransfers_HrmBranches_ToBranchId",
                        column: x => x.ToBranchId,
                        principalTable: "HrmBranches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HrmEmployeeTransfers_HrmDesignations_FromDesignationId",
                        column: x => x.FromDesignationId,
                        principalTable: "HrmDesignations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HrmEmployeeTransfers_HrmDesignations_ToDesignationId",
                        column: x => x.ToDesignationId,
                        principalTable: "HrmDesignations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HrmEmployeeTransfers_HrmSections_FromSectionId",
                        column: x => x.FromSectionId,
                        principalTable: "HrmSections",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HrmEmployeeTransfers_HrmSections_ToSectionId",
                        column: x => x.ToSectionId,
                        principalTable: "HrmSections",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeNominees_EmployeeId",
                table: "HrmEmployeeNominees",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeNominees_TenantId_EmployeeId",
                table: "HrmEmployeeNominees",
                columns: new[] { "TenantId", "EmployeeId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_EmployeeId",
                table: "HrmEmployeePromotions",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_FromDesignationId",
                table: "HrmEmployeePromotions",
                column: "FromDesignationId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_FromJobGradeId",
                table: "HrmEmployeePromotions",
                column: "FromJobGradeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_TenantId_EffectiveDate",
                table: "HrmEmployeePromotions",
                columns: new[] { "TenantId", "EffectiveDate" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_TenantId_EmployeeId",
                table: "HrmEmployeePromotions",
                columns: new[] { "TenantId", "EmployeeId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_ToDesignationId",
                table: "HrmEmployeePromotions",
                column: "ToDesignationId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePromotions_ToJobGradeId",
                table: "HrmEmployeePromotions",
                column: "ToJobGradeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTerminations_EmployeeId",
                table: "HrmEmployeeTerminations",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTerminations_TenantId_EmployeeId",
                table: "HrmEmployeeTerminations",
                columns: new[] { "TenantId", "EmployeeId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTerminations_TenantId_TerminationDate",
                table: "HrmEmployeeTerminations",
                columns: new[] { "TenantId", "TerminationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_EmployeeId",
                table: "HrmEmployeeTransfers",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_FromBranchId",
                table: "HrmEmployeeTransfers",
                column: "FromBranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_FromDepartmentId",
                table: "HrmEmployeeTransfers",
                column: "FromDepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_FromDesignationId",
                table: "HrmEmployeeTransfers",
                column: "FromDesignationId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_FromSectionId",
                table: "HrmEmployeeTransfers",
                column: "FromSectionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_TenantId_EmployeeId",
                table: "HrmEmployeeTransfers",
                columns: new[] { "TenantId", "EmployeeId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_TenantId_TransferDate",
                table: "HrmEmployeeTransfers",
                columns: new[] { "TenantId", "TransferDate" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_ToBranchId",
                table: "HrmEmployeeTransfers",
                column: "ToBranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_ToDepartmentId",
                table: "HrmEmployeeTransfers",
                column: "ToDepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_ToDesignationId",
                table: "HrmEmployeeTransfers",
                column: "ToDesignationId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeTransfers_ToSectionId",
                table: "HrmEmployeeTransfers",
                column: "ToSectionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HrmEmployeeNominees");

            migrationBuilder.DropTable(
                name: "HrmEmployeePromotions");

            migrationBuilder.DropTable(
                name: "HrmEmployeeTerminations");

            migrationBuilder.DropTable(
                name: "HrmEmployeeTransfers");
        }
    }
}
