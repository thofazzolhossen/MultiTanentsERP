using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Services;
using MultiTERP.Domain.HRM.Entities;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class EmployeeInformationServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Employee_crud_persists_all_information_groups_and_replaces_children()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.TenantContext.SetTenant(tenantId, "acme");

        var department = new Department { TenantId = tenantId, Name = "Engineering", Code = "ENG" };
        var section = new Section { TenantId = tenantId, DepartmentId = department.Id, Name = "Platform", Code = "PLT" };
        var designation = new Designation { TenantId = tenantId, Name = "Senior Engineer", Code = "SE" };
        var jobGrade = new JobGrade { TenantId = tenantId, Name = "Senior Professional", Code = "JG-4" };
        var employeeType = new EmployeeType { TenantId = tenantId, Name = "Full Time", Code = "FT" };
        var shift = new Shift
        {
            TenantId = tenantId,
            Name = "Day Shift",
            Code = "DAY",
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(17, 0, 0)
        };
        var branch = new Branch { TenantId = tenantId, Name = "Acme Headquarters", Code = "ACME-HQ" };
        harness.Db.AddRange(department, section, designation, jobGrade, employeeType, shift, branch);
        await harness.Db.SaveChangesAsync();

        var service = new EmployeeInformationService(
            harness.Db,
            new FakeCurrentUser(userId, tenantId),
            new FixedClock(Now));

        var manager = await service.CreateAsync(new EmployeeInformationRequest
        {
            EmployeeNo = "EMP-000",
            FirstName = "Grace",
            LastName = "Hopper",
            Email = "grace.hopper@acme.example",
            JoinedOn = new DateTime(2020, 1, 6),
            EmploymentStatus = "Active",
            IsActive = true
        });

        var request = new EmployeeInformationRequest
        {
            EmployeeNo = " EMP-001 ",
            FirstName = " Ada ",
            MiddleName = " Augusta ",
            LastName = " Lovelace ",
            PreferredName = "Ada",
            DateOfBirth = new DateTime(1990, 5, 10),
            Gender = "Female",
            MaritalStatus = "Married",
            BloodGroup = "O+",
            Nationality = "British",
            Religion = "None",
            NationalId = "NID-001",
            PassportNumber = "P-001",
            PassportExpiryDate = new DateTime(2030, 12, 31),
            Email = "ada.lovelace@acme.example",
            PersonalEmail = "ada@example.test",
            PhoneNumber = "+1 555 0100",
            AlternatePhone = "+1 555 0101",
            PresentAddress = "1 Analytical Engine Way",
            PresentCity = "London",
            PresentState = "Greater London",
            PresentPostalCode = "SW1A 1AA",
            PresentCountry = "United Kingdom",
            PermanentAddress = "2 Difference Road",
            PermanentCity = "Manchester",
            PermanentState = "Greater Manchester",
            PermanentPostalCode = "M1 1AA",
            PermanentCountry = "United Kingdom",
            WorkLocation = "London HQ",
            DepartmentId = department.Id,
            SectionId = section.Id,
            DesignationId = designation.Id,
            JobGradeId = jobGrade.Id,
            EmployeeTypeId = employeeType.Id,
            ShiftId = shift.Id,
            BranchId = branch.Id,
            ReportingToId = manager.Id,
            JoinedOn = new DateTime(2024, 2, 1),
            ConfirmationDate = new DateTime(2024, 8, 1),
            ProbationEndDate = new DateTime(2024, 7, 31),
            ContractStartDate = new DateTime(2024, 2, 1),
            ContractEndDate = new DateTime(2027, 1, 31),
            ResignationDate = new DateTime(2028, 1, 15),
            TerminationDate = new DateTime(2028, 1, 31),
            TerminationReason = "Resigned",
            EmploymentStatus = " On Leave ",
            MonthlySalary = 9500m,
            IsActive = true,
            BankName = "First Bank",
            BankAccountTitle = "Ada Lovelace",
            BankAccountNumber = "123456789",
            BankBranch = "Main",
            BankRoutingNumber = "011000015",
            BankSwiftCode = "FIRSTUS33",
            BankIban = "GB00TEST123456",
            TaxIdentifier = "TAX-001",
            SocialSecurityNumber = "SSN-001",
            ProvidentFundNumber = "PF-001",
            PensionNumber = "PEN-001",
            HealthInsuranceProvider = "Health Co",
            HealthInsurancePolicyNumber = "POL-001",
            HealthInsuranceExpiryDate = new DateTime(2027, 12, 31),
            Remarks = "  Key contributor  ",
            Educations =
            [
                new EmployeeEducationRequest
                {
                    Qualification = " BSc Computer Science ",
                    Institution = "University of London",
                    FieldOfStudy = "Computing",
                    Grade = "First Class",
                    StartDate = new DateTime(2008, 9, 1),
                    EndDate = new DateTime(2011, 6, 30),
                    IsCompleted = true,
                    Remarks = "Honours"
                }
            ],
            AcademicRecords =
            [
                new EmployeeAcademicRecordRequest
                {
                    Examination = "A Levels",
                    BoardOrUniversity = "Cambridge",
                    Institution = "City College",
                    PassingYear = 2008,
                    RollNumber = "R-100",
                    GradeOrPercentage = "A*",
                    Subjects = "Maths, Physics",
                    Remarks = "Top result"
                }
            ],
            EmploymentRecords =
            [
                new EmployeeEmploymentRecordRequest
                {
                    CompanyName = "Analytical Ltd",
                    JobTitle = "Engineer",
                    Department = "Computing",
                    EmploymentType = "Full Time",
                    Location = "London",
                    StartDate = new DateTime(2011, 7, 1),
                    EndDate = new DateTime(2024, 1, 31),
                    LastSalary = 8500m,
                    ReportingTo = "Charles Babbage",
                    ReasonForLeaving = "Career growth",
                    IsCurrent = false,
                    Remarks = "Relevant experience"
                }
            ],
            Parents =
            [
                new EmployeeParentRequest
                {
                    Relationship = "Father",
                    Name = "George Byron",
                    Occupation = "Retired",
                    Organization = "None",
                    Phone = "+1 555 0102",
                    Email = "george@example.test",
                    Address = "London",
                    NationalId = "NID-P1",
                    DateOfBirth = new DateTime(1955, 1, 1),
                    IsPrimary = true,
                    Remarks = "Primary contact"
                }
            ],
            JobResponsibilities =
            [
                new EmployeeJobResponsibilityRequest
                {
                    Title = "Platform delivery",
                    Description = "Deliver shared platform improvements",
                    Kpi = "99.9% availability",
                    Priority = "High",
                    StartDate = new DateTime(2024, 2, 1),
                    EndDate = new DateTime(2026, 12, 31),
                    IsCurrent = true,
                    Remarks = "Annual objective"
                }
            ],
            SalaryDetails =
            [
                new EmployeeSalaryDetailRequest
                {
                    EffectiveDate = new DateTime(2026, 1, 1),
                    BasicSalary = 7000m,
                    HouseAllowance = 1000m,
                    MedicalAllowance = 500m,
                    TransportAllowance = 500m,
                    OtherAllowance = 500m,
                    GrossSalary = 9500m,
                    TaxAmount = 1500m,
                    OtherDeductions = 200m,
                    NetSalary = 7800m,
                    Currency = " gbp ",
                    PayFrequency = "Monthly",
                    PaymentMethod = "Bank Transfer",
                    Notes = "Annual revision"
                }
            ],
            Children =
            [
                new EmployeeChildRequest
                {
                    Name = "Annabella",
                    Gender = "Female",
                    DateOfBirth = new DateTime(2018, 3, 15),
                    SchoolOrOccupation = "St Mary School",
                    NationalId = "NID-C1",
                    IsDependent = true,
                    Remarks = "Dependant"
                }
            ],
            EmergencyContacts =
            [
                new EmployeeEmergencyContactRequest
                {
                    Name = "Charles Babbage",
                    Relationship = "Friend",
                    Phone = "+1 555 0103",
                    AlternatePhone = "+1 555 0104",
                    Email = "charles@example.test",
                    Address = "London",
                    IsPrimary = true,
                    Remarks = "Available anytime"
                }
            ]
        };

        var created = await service.CreateAsync(request);

        Assert.Equal("EMP-001", created.EmployeeNo);
        Assert.Equal("Ada", created.FirstName);
        Assert.Equal("Augusta", created.MiddleName);
        Assert.Equal("Lovelace", created.LastName);
        Assert.Equal("Ada Lovelace", created.FirstName + " " + created.LastName);
        Assert.Equal("Engineering", created.DepartmentName);
        Assert.Equal("Platform", created.SectionName);
        Assert.Equal("Senior Engineer", created.DesignationName);
        Assert.Equal("Senior Professional", created.JobGradeName);
        Assert.Equal("Full Time", created.EmployeeTypeName);
        Assert.Equal("Day Shift", created.ShiftName);
        Assert.Equal("Acme Headquarters", created.BranchName);
        Assert.Equal("Grace Hopper", created.ReportingToName);
        Assert.Equal("On Leave", created.EmploymentStatus);
        Assert.Equal("Key contributor", created.Remarks);
        Assert.Equal(new DateTime(1990, 5, 10), created.DateOfBirth);
        Assert.Equal(new DateTime(2030, 12, 31), created.PassportExpiryDate);
        Assert.Equal("GBP", created.SalaryDetails.Single().Currency);
        Assert.Single(created.Educations);
        Assert.Equal("BSc Computer Science", created.Educations[0].Qualification);
        Assert.Single(created.AcademicRecords);
        Assert.Equal(2008, created.AcademicRecords[0].PassingYear);
        Assert.Single(created.EmploymentRecords);
        Assert.Equal(8500m, created.EmploymentRecords[0].LastSalary);
        Assert.Single(created.Parents);
        Assert.Equal("George Byron", created.Parents[0].Name);
        Assert.Single(created.JobResponsibilities);
        Assert.Equal("99.9% availability", created.JobResponsibilities[0].Kpi);
        Assert.Single(created.SalaryDetails);
        Assert.Equal(7800m, created.SalaryDetails[0].NetSalary);
        Assert.Single(created.Children);
        Assert.Equal("Annabella", created.Children[0].Name);
        Assert.Single(created.EmergencyContacts);
        Assert.Equal("Charles Babbage", created.EmergencyContacts[0].Name);

        var duplicateRequest = new EmployeeInformationRequest
        {
            EmployeeNo = "EMP-001",
            FirstName = "Duplicate",
            LastName = "Person",
            Email = "duplicate@acme.example",
            JoinedOn = new DateTime(2026, 1, 1)
        };
        var duplicate = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(duplicateRequest));
        Assert.Contains("already exists", string.Join(" ", duplicate.Errors));

        request.ReportingToId = created.Id;
        var selfReporting = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.UpdateAsync(created.Id, request));
        Assert.Contains("report to themselves", string.Join(" ", selfReporting.Errors));

        var uploaded = await service.AddFileAsync(created.Id, new EmployeeFileUploadData(
            "Passport scan",
            "Passport",
            "passport.pdf",
            "application/pdf",
            3,
            "Verified",
            [1, 2, 3]));

        Assert.Equal("Passport scan", uploaded.Title);
        Assert.Equal(3, uploaded.FileSize);

        var downloaded = await service.GetFileAsync(uploaded.Id);
        Assert.NotNull(downloaded);
        Assert.Equal("passport.pdf", downloaded!.FileName);
        Assert.Equal(new byte[] { 1, 2, 3 }, downloaded.Content);

        request.ReportingToId = manager.Id;
        request.FirstName = " Augusta ";
        request.DesignationId = null;
        request.Educations =
        [
            new EmployeeEducationRequest
            {
                Qualification = "MBA",
                Institution = "Business School",
                StartDate = new DateTime(2025, 1, 1),
                EndDate = new DateTime(2026, 12, 1),
                IsCompleted = false
            }
        ];
        request.AcademicRecords = [];
        request.EmploymentRecords = [];
        request.Parents = [];
        request.JobResponsibilities = [];
        request.SalaryDetails = [];
        request.Children = [];
        request.EmergencyContacts = [];

        await service.UpdateAsync(created.Id, request);

        var updated = await service.GetAsync(created.Id);
        Assert.NotNull(updated);
        Assert.Equal("Augusta", updated!.FirstName);
        Assert.Null(updated.DesignationId);
        Assert.Null(updated.DesignationName);
        Assert.Single(updated.Educations);
        Assert.Equal("MBA", updated.Educations[0].Qualification);
        Assert.False(updated.Educations[0].IsCompleted);
        Assert.Empty(updated.AcademicRecords);
        Assert.Empty(updated.EmploymentRecords);
        Assert.Empty(updated.Parents);
        Assert.Empty(updated.JobResponsibilities);
        Assert.Empty(updated.SalaryDetails);
        Assert.Empty(updated.Children);
        Assert.Empty(updated.EmergencyContacts);
        Assert.Single(updated.Files);

        // Photo path persists independently of the main employee form updates.
        Assert.Null(await service.SetPhotoAsync(created.Id, "/image/employee/first.png"));
        Assert.Equal("/image/employee/first.png", (await service.GetAsync(created.Id))!.PhotoPath);
        Assert.Equal(
            "/image/employee/first.png",
            await service.SetPhotoAsync(created.Id, " /image/employee/second.png "));
        Assert.Equal("/image/employee/second.png", (await service.GetAsync(created.Id))!.PhotoPath);

        await service.DeleteFileAsync(uploaded.Id);
        Assert.Null(await service.GetFileAsync(uploaded.Id));
        Assert.Empty((await service.GetAsync(created.Id))!.Files);

        var secondFile = await service.AddFileAsync(created.Id, new EmployeeFileUploadData(
            "Contract",
            "Contract",
            "contract.txt",
            "text/plain",
            5,
            null,
            [4, 5, 6, 7, 8]));

        await service.DeleteAsync(created.Id);

        Assert.Null(await service.GetAsync(created.Id));
        var remaining = await service.GetAllAsync();
        Assert.Single(remaining);
        Assert.Equal("EMP-000", remaining[0].EmployeeNo);
        Assert.Null(await service.GetFileAsync(secondFile.Id));
    }

    [Fact]
    public async Task Employee_information_is_tenant_isolated_and_rejects_foreign_references()
    {
        await using var harness = new TestHarness();
        var acmeId = Guid.NewGuid();
        var globexId = Guid.NewGuid();
        harness.AddTenant(acmeId, "acme");
        harness.AddTenant(globexId, "globex");

        harness.TenantContext.SetTenant(acmeId, "acme");
        var acmeDepartment = new Department { TenantId = acmeId, Name = "Acme Engineering", Code = "ENG" };
        harness.Db.Departments.Add(acmeDepartment);
        await harness.Db.SaveChangesAsync();

        var acmeService = new EmployeeInformationService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), acmeId),
            new FixedClock(Now));

        var acmeEmployee = await acmeService.CreateAsync(new EmployeeInformationRequest
        {
            EmployeeNo = "EMP-100",
            FirstName = "Acme",
            LastName = "Employee",
            Email = "acme.employee@acme.example",
            DepartmentId = acmeDepartment.Id,
            JoinedOn = new DateTime(2026, 1, 5),
            IsActive = true
        });

        var acmeFile = await acmeService.AddFileAsync(acmeEmployee.Id, new EmployeeFileUploadData(
            "Acme document",
            "Other",
            "acme.txt",
            "text/plain",
            4,
            null,
            [9, 8, 7, 6]));

        harness.TenantContext.SetTenant(globexId, "globex");
        var globexService = new EmployeeInformationService(
            harness.Db,
            new FakeCurrentUser(Guid.NewGuid(), globexId),
            new FixedClock(Now));

        Assert.Null(await globexService.GetAsync(acmeEmployee.Id));
        Assert.Empty(await globexService.GetAllAsync());
        Assert.Empty((await globexService.GetLookupsAsync()).Managers);
        Assert.Null(await globexService.GetFileAsync(acmeFile.Id));

        var foreignManager = await Assert.ThrowsAsync<ValidationAppException>(() =>
            globexService.CreateAsync(new EmployeeInformationRequest
            {
                EmployeeNo = "EMP-100",
                FirstName = "Globex",
                LastName = "Employee",
                Email = "globex.employee@globex.example",
                ReportingToId = acmeEmployee.Id,
                JoinedOn = new DateTime(2026, 1, 5),
                IsActive = true
            }));
        Assert.Contains("reporting manager", string.Join(" ", foreignManager.Errors));

        var globexEmployee = await globexService.CreateAsync(new EmployeeInformationRequest
        {
            EmployeeNo = "EMP-100",
            FirstName = "Globex",
            LastName = "Employee",
            Email = "globex.employee@globex.example",
            JoinedOn = new DateTime(2026, 1, 5),
            IsActive = true
        });

        Assert.Equal("EMP-100", globexEmployee.EmployeeNo);
        Assert.Single(await globexService.GetAllAsync());
        Assert.Single((await globexService.GetLookupsAsync()).Managers);

        var foreignDepartment = await Assert.ThrowsAsync<ValidationAppException>(() =>
            globexService.UpdateAsync(globexEmployee.Id, new EmployeeInformationRequest
            {
                EmployeeNo = "EMP-100",
                FirstName = "Globex",
                LastName = "Employee",
                Email = "globex.employee@globex.example",
                DepartmentId = acmeDepartment.Id,
                JoinedOn = new DateTime(2026, 1, 5),
                IsActive = true
            }));
        Assert.Contains("department", string.Join(" ", foreignDepartment.Errors));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            globexService.UpdateAsync(acmeEmployee.Id, new EmployeeInformationRequest
            {
                EmployeeNo = "EMP-999",
                FirstName = "Hijack",
                LastName = "Attempt",
                Email = "hijack@globex.example",
                JoinedOn = new DateTime(2026, 1, 5),
                IsActive = true
            }));

        await Assert.ThrowsAsync<NotFoundException>(() => globexService.DeleteAsync(acmeEmployee.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => globexService.SetPhotoAsync(acmeEmployee.Id, "/image/employee/x.png"));
        await Assert.ThrowsAsync<NotFoundException>(() => globexService.DeleteFileAsync(acmeFile.Id));

        var foreignUpload = await Assert.ThrowsAsync<ValidationAppException>(() =>
            globexService.AddFileAsync(acmeEmployee.Id, new EmployeeFileUploadData(
                "Foreign upload",
                "Other",
                "foreign.txt",
                "text/plain",
                1,
                null,
                [1])));
        Assert.Contains("Save the employee", string.Join(" ", foreignUpload.Errors));

        harness.TenantContext.SetTenant(acmeId, "acme");
        Assert.Equal("Acme Employee", acmeEmployee.FirstName + " " + acmeEmployee.LastName);
        Assert.Single(await acmeService.GetAllAsync());
        var file = await acmeService.GetFileAsync(acmeFile.Id);
        Assert.NotNull(file);
        Assert.Equal(new byte[] { 9, 8, 7, 6 }, file!.Content);
    }

    private sealed class FakeCurrentUser(Guid? userId, Guid? tenantId) : ICurrentUserService
    {
        public Guid? UserId { get; } = userId;
        public string? UserName => "admin@example.test";
        public string? DisplayName => "Test Admin";
        public Guid? TenantId { get; } = tenantId;
        public string? TenantSlug => "acme";
        public bool IsHost => false;
        public bool IsAuthenticated => true;
    }

    private sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }
}
