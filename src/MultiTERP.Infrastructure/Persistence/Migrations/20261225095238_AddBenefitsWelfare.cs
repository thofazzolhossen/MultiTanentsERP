using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBenefitsWelfare : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HrmBonusSetups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    BonusType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CalculationType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Percentage = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    PercentageBase = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EligibilityMonths = table.Column<int>(type: "int", nullable: false),
                    IsTaxable = table.Column<bool>(type: "bit", nullable: false),
                    EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_HrmBonusSetups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HrmEmployeeBenefitAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BenefitName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    BenefitCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    BenefitType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EnrollmentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EffectiveTo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmployerContribution = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EmployeeContribution = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CoverageAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                    table.PrimaryKey("PK_HrmEmployeeBenefitAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmEmployeeBenefitAssignments_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmEmployeeBenefitAssignments_HrmBranches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "HrmBranches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HrmEmployeeLoanApplications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoanNo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LoanType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    LoanAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    InstallmentCount = table.Column<int>(type: "int", nullable: false),
                    MonthlyInstallment = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    InterestRatePercent = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ApplicationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApprovalRemarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DisbursedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DisbursedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PaymentMethod = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    DisbursementReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TotalRecovered = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OutstandingAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_HrmEmployeeLoanApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmEmployeeLoanApplications_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmEmployeeLoanApplications_HrmBranches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "HrmBranches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HrmGratuityPolicySetups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GratuityDaysPerYear = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    WorkingDaysPerMonth = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    EligibilityYears = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    MaximumAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CalculationBase = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_HrmGratuityPolicySetups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HrmProvidentFundSetups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EmployeeContributionPercent = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    EmployerContributionPercent = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    ContributionBase = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    InterestRatePercent = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    EligibilityMonths = table.Column<int>(type: "int", nullable: false),
                    EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_HrmProvidentFundSetups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HrmFestivalBonusEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BonusSetupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FestivalName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    BonusYear = table.Column<int>(type: "int", nullable: false),
                    BasicSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    BonusAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_HrmFestivalBonusEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmFestivalBonusEntries_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmFestivalBonusEntries_HrmBonusSetups_BonusSetupId",
                        column: x => x.BonusSetupId,
                        principalTable: "HrmBonusSetups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmFestivalBonusEntries_HrmBranches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "HrmBranches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HrmEmployeeLoanRecoveries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeLoanApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InstallmentNo = table.Column<int>(type: "int", nullable: false),
                    RecoveryDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Mode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                    table.PrimaryKey("PK_HrmEmployeeLoanRecoveries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmEmployeeLoanRecoveries_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmEmployeeLoanRecoveries_HrmBranches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "HrmBranches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmEmployeeLoanRecoveries_HrmEmployeeLoanApplications_EmployeeLoanApplicationId",
                        column: x => x.EmployeeLoanApplicationId,
                        principalTable: "HrmEmployeeLoanApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HrmGratuityCalculations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GratuityPolicySetupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    JoinDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CalculationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    YearsOfService = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    LastBasicSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    GratuityAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                    table.PrimaryKey("PK_HrmGratuityCalculations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmGratuityCalculations_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmGratuityCalculations_HrmBranches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "HrmBranches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmGratuityCalculations_HrmGratuityPolicySetups_GratuityPolicySetupId",
                        column: x => x.GratuityPolicySetupId,
                        principalTable: "HrmGratuityPolicySetups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HrmEmployeePfContributions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProvidentFundSetupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PayYear = table.Column<int>(type: "int", nullable: false),
                    PayMonth = table.Column<int>(type: "int", nullable: false),
                    BasicSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EmployeeContribution = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EmployerContribution = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    InterestAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalContribution = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                    table.PrimaryKey("PK_HrmEmployeePfContributions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmEmployeePfContributions_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmEmployeePfContributions_HrmBranches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "HrmBranches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmEmployeePfContributions_HrmProvidentFundSetups_ProvidentFundSetupId",
                        column: x => x.ProvidentFundSetupId,
                        principalTable: "HrmProvidentFundSetups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HrmGratuitySettlements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GratuityCalculationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SettlementDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SettledAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReferenceNo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                    table.PrimaryKey("PK_HrmGratuitySettlements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrmGratuitySettlements_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmGratuitySettlements_HrmBranches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "HrmBranches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrmGratuitySettlements_HrmGratuityCalculations_GratuityCalculationId",
                        column: x => x.GratuityCalculationId,
                        principalTable: "HrmGratuityCalculations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HrmBonusSetups_TenantId_Code",
                table: "HrmBonusSetups",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HrmBonusSetups_TenantId_Name",
                table: "HrmBonusSetups",
                columns: new[] { "TenantId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBenefitAssignments_BranchId",
                table: "HrmEmployeeBenefitAssignments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBenefitAssignments_EmployeeId",
                table: "HrmEmployeeBenefitAssignments",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBenefitAssignments_TenantId_BranchId",
                table: "HrmEmployeeBenefitAssignments",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBenefitAssignments_TenantId_EmployeeId_BenefitCode",
                table: "HrmEmployeeBenefitAssignments",
                columns: new[] { "TenantId", "EmployeeId", "BenefitCode" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeBenefitAssignments_TenantId_Status",
                table: "HrmEmployeeBenefitAssignments",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanApplications_BranchId",
                table: "HrmEmployeeLoanApplications",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanApplications_EmployeeId",
                table: "HrmEmployeeLoanApplications",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanApplications_TenantId_BranchId",
                table: "HrmEmployeeLoanApplications",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanApplications_TenantId_EmployeeId",
                table: "HrmEmployeeLoanApplications",
                columns: new[] { "TenantId", "EmployeeId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanApplications_TenantId_LoanNo",
                table: "HrmEmployeeLoanApplications",
                columns: new[] { "TenantId", "LoanNo" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanApplications_TenantId_Status",
                table: "HrmEmployeeLoanApplications",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanRecoveries_BranchId",
                table: "HrmEmployeeLoanRecoveries",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanRecoveries_EmployeeId",
                table: "HrmEmployeeLoanRecoveries",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanRecoveries_EmployeeLoanApplicationId",
                table: "HrmEmployeeLoanRecoveries",
                column: "EmployeeLoanApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanRecoveries_TenantId_BranchId",
                table: "HrmEmployeeLoanRecoveries",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanRecoveries_TenantId_EmployeeId",
                table: "HrmEmployeeLoanRecoveries",
                columns: new[] { "TenantId", "EmployeeId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeeLoanRecoveries_TenantId_EmployeeLoanApplicationId",
                table: "HrmEmployeeLoanRecoveries",
                columns: new[] { "TenantId", "EmployeeLoanApplicationId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePfContributions_BranchId",
                table: "HrmEmployeePfContributions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePfContributions_EmployeeId",
                table: "HrmEmployeePfContributions",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePfContributions_ProvidentFundSetupId",
                table: "HrmEmployeePfContributions",
                column: "ProvidentFundSetupId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePfContributions_TenantId_BranchId",
                table: "HrmEmployeePfContributions",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePfContributions_TenantId_EmployeeId_PayYear_PayMonth",
                table: "HrmEmployeePfContributions",
                columns: new[] { "TenantId", "EmployeeId", "PayYear", "PayMonth" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePfContributions_TenantId_PayYear_PayMonth",
                table: "HrmEmployeePfContributions",
                columns: new[] { "TenantId", "PayYear", "PayMonth" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmEmployeePfContributions_TenantId_Status",
                table: "HrmEmployeePfContributions",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmFestivalBonusEntries_BonusSetupId",
                table: "HrmFestivalBonusEntries",
                column: "BonusSetupId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmFestivalBonusEntries_BranchId",
                table: "HrmFestivalBonusEntries",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmFestivalBonusEntries_EmployeeId",
                table: "HrmFestivalBonusEntries",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmFestivalBonusEntries_TenantId_BonusYear",
                table: "HrmFestivalBonusEntries",
                columns: new[] { "TenantId", "BonusYear" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmFestivalBonusEntries_TenantId_BranchId",
                table: "HrmFestivalBonusEntries",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmFestivalBonusEntries_TenantId_EmployeeId_FestivalName_BonusYear",
                table: "HrmFestivalBonusEntries",
                columns: new[] { "TenantId", "EmployeeId", "FestivalName", "BonusYear" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HrmFestivalBonusEntries_TenantId_Status",
                table: "HrmFestivalBonusEntries",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityCalculations_BranchId",
                table: "HrmGratuityCalculations",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityCalculations_EmployeeId",
                table: "HrmGratuityCalculations",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityCalculations_GratuityPolicySetupId",
                table: "HrmGratuityCalculations",
                column: "GratuityPolicySetupId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityCalculations_TenantId_BranchId",
                table: "HrmGratuityCalculations",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityCalculations_TenantId_EmployeeId",
                table: "HrmGratuityCalculations",
                columns: new[] { "TenantId", "EmployeeId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityCalculations_TenantId_Status",
                table: "HrmGratuityCalculations",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityPolicySetups_TenantId_Code",
                table: "HrmGratuityPolicySetups",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuityPolicySetups_TenantId_Name",
                table: "HrmGratuityPolicySetups",
                columns: new[] { "TenantId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuitySettlements_BranchId",
                table: "HrmGratuitySettlements",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuitySettlements_EmployeeId",
                table: "HrmGratuitySettlements",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuitySettlements_GratuityCalculationId",
                table: "HrmGratuitySettlements",
                column: "GratuityCalculationId");

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuitySettlements_TenantId_BranchId",
                table: "HrmGratuitySettlements",
                columns: new[] { "TenantId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuitySettlements_TenantId_EmployeeId",
                table: "HrmGratuitySettlements",
                columns: new[] { "TenantId", "EmployeeId" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmGratuitySettlements_TenantId_Status",
                table: "HrmGratuitySettlements",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_HrmProvidentFundSetups_TenantId_Code",
                table: "HrmProvidentFundSetups",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HrmProvidentFundSetups_TenantId_Name",
                table: "HrmProvidentFundSetups",
                columns: new[] { "TenantId", "Name" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HrmEmployeeBenefitAssignments");

            migrationBuilder.DropTable(
                name: "HrmEmployeeLoanRecoveries");

            migrationBuilder.DropTable(
                name: "HrmEmployeePfContributions");

            migrationBuilder.DropTable(
                name: "HrmFestivalBonusEntries");

            migrationBuilder.DropTable(
                name: "HrmGratuitySettlements");

            migrationBuilder.DropTable(
                name: "HrmEmployeeLoanApplications");

            migrationBuilder.DropTable(
                name: "HrmProvidentFundSetups");

            migrationBuilder.DropTable(
                name: "HrmBonusSetups");

            migrationBuilder.DropTable(
                name: "HrmGratuityCalculations");

            migrationBuilder.DropTable(
                name: "HrmGratuityPolicySetups");
        }
    }
}
