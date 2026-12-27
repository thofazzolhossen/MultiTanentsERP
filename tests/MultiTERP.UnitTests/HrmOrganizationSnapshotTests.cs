using Microsoft.EntityFrameworkCore;
using MultiTERP.Domain.HRM.Entities;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class HrmOrganizationSnapshotTests
{
    [Fact]
    public async Task Save_changes_stamps_organization_snapshot_on_hrm_employee_records()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();

        var branch = new Branch { TenantId = tenantId, Name = "Head Office", Code = "HO" };
        var department = new Department { TenantId = tenantId, Name = "Engineering", Code = "ENG" };
        var section = new Section
        {
            TenantId = tenantId,
            DepartmentId = department.Id,
            Name = "Platform",
            Code = "PLT"
        };
        var employee = new Employee
        {
            TenantId = tenantId,
            EmployeeNo = "EMP-001",
            FirstName = "Ada",
            LastName = "Lovelace",
            Email = "ada@example.test",
            JoinedOn = new DateTime(2024, 1, 1),
            EmploymentStatus = "Active",
            IsActive = true,
            BranchId = branch.Id,
            DepartmentId = department.Id,
            SectionId = section.Id
        };

        harness.Db.AddRange(branch, department, section, employee);
        await harness.Db.SaveChangesAsync();
        harness.Db.ChangeTracker.Clear();

        var leaveApplication = new LeaveApplication
        {
            TenantId = tenantId,
            EmployeeId = employee.Id,
            FromDate = new DateTime(2026, 12, 1),
            ToDate = new DateTime(2026, 12, 2),
            TotalDays = 2,
            Reason = "Vacation"
        };
        var overtimeRequest = new OvertimeRequest
        {
            TenantId = tenantId,
            EmployeeId = employee.Id,
            OvertimeDate = new DateTime(2026, 12, 1),
            Reason = "Release"
        };
        var education = new EmployeeEducation
        {
            TenantId = tenantId,
            EmployeeId = employee.Id,
            Qualification = "BSc"
        };

        harness.Db.AddRange(leaveApplication, overtimeRequest, education);
        await harness.Db.SaveChangesAsync();
        harness.Db.ChangeTracker.Clear();

        Assert.Equal(branch.Id, leaveApplication.BranchId);
        Assert.Equal(department.Id, leaveApplication.DepartmentId);
        Assert.Equal(section.Id, leaveApplication.SectionId);
        Assert.Equal(branch.Id, overtimeRequest.BranchId);
        Assert.Equal(department.Id, overtimeRequest.DepartmentId);
        Assert.Equal(section.Id, overtimeRequest.SectionId);
        Assert.Equal(branch.Id, education.BranchId);
        Assert.Equal(department.Id, education.DepartmentId);
        Assert.Equal(section.Id, education.SectionId);

        var approval = new LeaveApproval
        {
            TenantId = tenantId,
            LeaveApplicationId = leaveApplication.Id,
            Level = 1,
            Decision = "Approved",
            DecidedAt = DateTime.UtcNow
        };
        harness.Db.LeaveApprovals.Add(approval);
        await harness.Db.SaveChangesAsync();

        Assert.Equal(branch.Id, approval.BranchId);
        Assert.Equal(department.Id, approval.DepartmentId);
        Assert.Equal(section.Id, approval.SectionId);
    }

    [Fact]
    public async Task Save_changes_keeps_explicit_branch_and_fills_missing_units_from_employee()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var branch = new Branch { TenantId = tenantId, Name = "Branch A", Code = "A" };
        var otherBranch = new Branch { TenantId = tenantId, Name = "Branch B", Code = "B" };
        var department = new Department { TenantId = tenantId, Name = "Finance", Code = "FIN" };
        var section = new Section
        {
            TenantId = tenantId,
            DepartmentId = department.Id,
            Name = "Payroll",
            Code = "PAY"
        };
        var employee = new Employee
        {
            TenantId = tenantId,
            EmployeeNo = "EMP-002",
            FirstName = "Grace",
            LastName = "Hopper",
            Email = "grace@example.test",
            JoinedOn = new DateTime(2024, 1, 1),
            EmploymentStatus = "Active",
            IsActive = true,
            BranchId = branch.Id,
            DepartmentId = department.Id,
            SectionId = section.Id
        };
        harness.Db.AddRange(branch, otherBranch, department, section, employee);
        await harness.Db.SaveChangesAsync();

        var assignment = new EmployeeBenefitAssignment
        {
            TenantId = tenantId,
            EmployeeId = employee.Id,
            BranchId = otherBranch.Id,
            BenefitName = "Health",
            BenefitCode = "HLT",
            BenefitType = "Health Insurance"
        };
        harness.Db.EmployeeBenefitAssignments.Add(assignment);
        await harness.Db.SaveChangesAsync();

        Assert.Equal(otherBranch.Id, assignment.BranchId);
        Assert.Equal(department.Id, assignment.DepartmentId);
        Assert.Equal(section.Id, assignment.SectionId);
    }
}
