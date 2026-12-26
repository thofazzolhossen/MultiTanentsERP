using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class EmployeeInformationService : IEmployeeInformationService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeInformationService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeInformationListDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.Employees
            .AsNoTracking()
            .OrderBy(e => e.EmployeeNo)
            .Select(e => new
            {
                e.Id,
                e.EmployeeNo,
                e.FirstName,
                e.MiddleName,
                e.LastName,
                e.Email,
                e.PhoneNumber,
                DepartmentName = e.Department != null ? e.Department.Name : null,
                DesignationName = e.DesignationRecord != null ? e.DesignationRecord.Name : e.Designation,
                BranchName = e.Branch != null ? e.Branch.Name : null,
                EmployeeTypeName = e.EmployeeTypeRecord != null ? e.EmployeeTypeRecord.Name : null,
                e.EmploymentStatus,
                e.IsActive,
                e.PhotoPath,
                e.CreationTime,
                e.LastModificationTime
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new EmployeeInformationListDto(
                r.Id,
                r.EmployeeNo,
                BuildFullName(r.FirstName, r.MiddleName, r.LastName),
                r.Email,
                r.PhoneNumber,
                r.DepartmentName,
                r.DesignationName,
                r.BranchName,
                r.EmployeeTypeName,
                r.EmploymentStatus,
                r.IsActive,
                r.PhotoPath,
                r.CreationTime,
                r.LastModificationTime))
            .ToList();
    }

    public async Task<EmployeeInformationDetailDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.Section)
            .Include(e => e.DesignationRecord)
            .Include(e => e.JobGradeRecord)
            .Include(e => e.EmployeeTypeRecord)
            .Include(e => e.ShiftRecord)
            .Include(e => e.Branch)
            .Include(e => e.ReportingTo)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (employee is null)
        {
            return null;
        }

        var educations = await _db.EmployeeEducations.AsNoTracking()
            .Where(x => x.EmployeeId == id)
            .OrderBy(x => x.EndDate).ThenBy(x => x.Qualification)
            .Select(x => new EmployeeEducationDto(x.Id, x.Qualification, x.Institution, x.FieldOfStudy,
                x.Grade, x.StartDate, x.EndDate, x.IsCompleted, x.Remarks))
            .ToListAsync(cancellationToken);

        var academicRecords = await _db.EmployeeAcademicRecords.AsNoTracking()
            .Where(x => x.EmployeeId == id)
            .OrderBy(x => x.PassingYear).ThenBy(x => x.Examination)
            .Select(x => new EmployeeAcademicRecordDto(x.Id, x.Examination, x.BoardOrUniversity,
                x.Institution, x.PassingYear, x.RollNumber, x.GradeOrPercentage, x.Subjects, x.Remarks))
            .ToListAsync(cancellationToken);

        var employmentRecords = await _db.EmployeeEmploymentRecords.AsNoTracking()
            .Where(x => x.EmployeeId == id)
            .OrderByDescending(x => x.IsCurrent).ThenByDescending(x => x.StartDate)
            .Select(x => new EmployeeEmploymentRecordDto(x.Id, x.CompanyName, x.JobTitle, x.Department,
                x.EmploymentType, x.Location, x.StartDate, x.EndDate, x.LastSalary, x.ReportingTo,
                x.ReasonForLeaving, x.IsCurrent, x.Remarks))
            .ToListAsync(cancellationToken);

        var parents = await _db.EmployeeParents.AsNoTracking()
            .Where(x => x.EmployeeId == id)
            .OrderByDescending(x => x.IsPrimary).ThenBy(x => x.Relationship).ThenBy(x => x.Name)
            .Select(x => new EmployeeParentDto(x.Id, x.Relationship, x.Name, x.Occupation,
                x.Organization, x.Phone, x.Email, x.Address, x.NationalId, x.DateOfBirth,
                x.IsPrimary, x.Remarks))
            .ToListAsync(cancellationToken);

        var responsibilities = await _db.EmployeeJobResponsibilities.AsNoTracking()
            .Where(x => x.EmployeeId == id)
            .OrderByDescending(x => x.IsCurrent).ThenBy(x => x.Title)
            .Select(x => new EmployeeJobResponsibilityDto(x.Id, x.Title, x.Description, x.Kpi,
                x.Priority, x.StartDate, x.EndDate, x.IsCurrent, x.Remarks))
            .ToListAsync(cancellationToken);

        var salaries = await _db.EmployeeSalaryDetails.AsNoTracking()
            .Where(x => x.EmployeeId == id)
            .OrderByDescending(x => x.EffectiveDate)
            .Select(x => new EmployeeSalaryDetailDto(x.Id, x.EffectiveDate, x.BasicSalary,
                x.HouseAllowance, x.MedicalAllowance, x.TransportAllowance, x.OtherAllowance,
                x.GrossSalary, x.TaxAmount, x.OtherDeductions, x.NetSalary, x.Currency,
                x.PayFrequency, x.PaymentMethod, x.Notes))
            .ToListAsync(cancellationToken);

        var children = await _db.EmployeeChildren.AsNoTracking()
            .Where(x => x.EmployeeId == id)
            .OrderBy(x => x.Name)
            .Select(x => new EmployeeChildDto(x.Id, x.Name, x.Gender, x.DateOfBirth,
                x.SchoolOrOccupation, x.NationalId, x.IsDependent, x.Remarks))
            .ToListAsync(cancellationToken);

        var emergencyContacts = await _db.EmployeeEmergencyContacts.AsNoTracking()
            .Where(x => x.EmployeeId == id)
            .OrderByDescending(x => x.IsPrimary).ThenBy(x => x.Name)
            .Select(x => new EmployeeEmergencyContactDto(x.Id, x.Name, x.Relationship, x.Phone,
                x.AlternatePhone, x.Email, x.Address, x.IsPrimary, x.Remarks))
            .ToListAsync(cancellationToken);

        var files = await _db.EmployeeFiles.AsNoTracking()
            .Where(x => x.EmployeeId == id)
            .OrderByDescending(x => x.CreationTime)
            .Select(x => new EmployeeFileDto(x.Id, x.Title, x.DocumentType, x.FileName,
                x.ContentType, x.FileSize, x.Remarks, x.CreationTime))
            .ToListAsync(cancellationToken);

        return new EmployeeInformationDetailDto(
            employee.Id,
            employee.EmployeeNo,
            employee.FirstName,
            employee.MiddleName,
            employee.LastName,
            employee.PreferredName,
            employee.DateOfBirth,
            employee.Gender,
            employee.MaritalStatus,
            employee.BloodGroup,
            employee.Nationality,
            employee.Religion,
            employee.NationalId,
            employee.PassportNumber,
            employee.PassportExpiryDate,
            employee.Email,
            employee.PersonalEmail,
            employee.PhoneNumber,
            employee.AlternatePhone,
            employee.PresentAddress,
            employee.PresentCity,
            employee.PresentState,
            employee.PresentPostalCode,
            employee.PresentCountry,
            employee.PermanentAddress,
            employee.PermanentCity,
            employee.PermanentState,
            employee.PermanentPostalCode,
            employee.PermanentCountry,
            employee.WorkLocation,
            employee.DepartmentId,
            employee.Department?.Name,
            employee.SectionId,
            employee.Section?.Name,
            employee.DesignationId,
            employee.DesignationRecord?.Name ?? employee.Designation,
            employee.JobGradeId,
            employee.JobGradeRecord?.Name,
            employee.EmployeeTypeId,
            employee.EmployeeTypeRecord?.Name,
            employee.ShiftId,
            employee.ShiftRecord?.Name,
            employee.BranchId,
            employee.Branch?.Name,
            employee.ReportingToId,
            employee.ReportingTo is null
                ? null
                : BuildFullName(employee.ReportingTo.FirstName, employee.ReportingTo.MiddleName, employee.ReportingTo.LastName),
            employee.JoinedOn,
            employee.ConfirmationDate,
            employee.ProbationEndDate,
            employee.ContractStartDate,
            employee.ContractEndDate,
            employee.ResignationDate,
            employee.TerminationDate,
            employee.TerminationReason,
            employee.EmploymentStatus,
            employee.MonthlySalary,
            employee.IsActive,
            employee.PhotoPath,
            employee.BankName,
            employee.BankAccountTitle,
            employee.BankAccountNumber,
            employee.BankBranch,
            employee.BankRoutingNumber,
            employee.BankSwiftCode,
            employee.BankIban,
            employee.TaxIdentifier,
            employee.SocialSecurityNumber,
            employee.ProvidentFundNumber,
            employee.PensionNumber,
            employee.HealthInsuranceProvider,
            employee.HealthInsurancePolicyNumber,
            employee.HealthInsuranceExpiryDate,
            employee.Remarks,
            educations,
            academicRecords,
            employmentRecords,
            parents,
            responsibilities,
            salaries,
            children,
            emergencyContacts,
            files);
    }

    public async Task<EmployeeInformationLookupsDto> GetLookupsAsync(
        Guid? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        var departments = await _db.Departments.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var sections = await _db.Sections.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var designations = await _db.Designations.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var jobGrades = await _db.JobGrades.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var employeeTypes = await _db.EmployeeTypes.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var shifts = await _db.Shifts.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var branches = await _db.Branches.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var managers = await _db.Employees.AsNoTracking()
            .Where(x => excludeEmployeeId == null || x.Id != excludeEmployeeId)
            .OrderBy(x => x.EmployeeNo)
            .Select(x => new { x.Id, x.EmployeeNo, x.FirstName, x.MiddleName, x.LastName })
            .ToListAsync(cancellationToken);

        return new EmployeeInformationLookupsDto(
            departments,
            sections,
            designations,
            jobGrades,
            employeeTypes,
            shifts,
            branches,
            managers.Select(m => new EmployeeManagerOptionDto(
                m.Id,
                m.EmployeeNo,
                BuildFullName(m.FirstName, m.MiddleName, m.LastName))).ToList());
    }

    public async Task<EmployeeInformationDetailDto> CreateAsync(
        EmployeeInformationRequest request,
        CancellationToken cancellationToken = default)
    {
        var employeeNo = request.EmployeeNo.Trim();
        await EnsureEmployeeNoUniqueAsync(employeeNo, null, cancellationToken);
        await EnsureReferencesAsync(request, null, cancellationToken);

        var now = _clock.UtcNow;
        var employee = new Employee
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        Apply(employee, request);
        employee.Designation = await GetDesignationNameAsync(request.DesignationId, cancellationToken);
        var hasExplicitSalaryDetails = HasSalaryDetails(request);

        _db.Employees.Add(employee);
        AddChildren(employee, request);
        await _db.SaveChangesAsync(cancellationToken);

        var salary = employee.MonthlySalary ??
            (hasExplicitSalaryDetails
                ? await GetLatestSalaryDetailBasicAsync(employee.Id, cancellationToken)
                : null);
        if (salary.HasValue)
        {
            await SalarySync.ApplyAsync(
                _db,
                employee,
                salary,
                _currentUser,
                now,
                cancellationToken,
                new SalarySyncOptions
                {
                    SyncSalaryDetail = !hasExplicitSalaryDetails
                });
            await _db.SaveChangesAsync(cancellationToken);
        }

        return (await GetAsync(employee.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeeInformationRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Employee), id);

        var employeeNo = request.EmployeeNo.Trim();
        await EnsureEmployeeNoUniqueAsync(employeeNo, id, cancellationToken);
        await EnsureReferencesAsync(request, id, cancellationToken);

        var previousSalary = employee.MonthlySalary;
        var previousDetailBasic = await GetLatestSalaryDetailBasicAsync(id, cancellationToken);
        var hasExplicitSalaryDetails = HasSalaryDetails(request);
        var now = _clock.UtcNow;

        Apply(employee, request);
        employee.Designation = await GetDesignationNameAsync(request.DesignationId, cancellationToken);
        employee.LastModificationTime = now;
        employee.LastModifierId = _currentUser.UserId;
        employee.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await ReplaceChildrenAsync(employee, request, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        var salaryChanged = previousSalary != employee.MonthlySalary;
        if (salaryChanged && employee.MonthlySalary.HasValue)
        {
            await SalarySync.ApplyAsync(
                _db,
                employee,
                employee.MonthlySalary,
                _currentUser,
                now,
                cancellationToken,
                new SalarySyncOptions
                {
                    SyncSalaryDetail = true
                });
            await _db.SaveChangesAsync(cancellationToken);
        }
        else if (!salaryChanged && hasExplicitSalaryDetails)
        {
            var detailBasic = await GetLatestSalaryDetailBasicAsync(id, cancellationToken);
            if (detailBasic.HasValue && detailBasic != previousDetailBasic)
            {
                await SalarySync.ApplyAsync(
                    _db,
                    employee,
                    detailBasic,
                    _currentUser,
                    now,
                    cancellationToken,
                    new SalarySyncOptions
                    {
                        SyncSalaryDetail = false
                    });
                await _db.SaveChangesAsync(cancellationToken);
            }
        }
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Employee), id);

        await ReplaceChildrenAsync(employee, new EmployeeInformationRequest(), cancellationToken, removeFiles: true);
        _db.Employees.Remove(employee);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> SetPhotoAsync(
        Guid id,
        string? photoPath,
        CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Employee), id);

        var previousPath = employee.PhotoPath;
        employee.PhotoPath = TrimOrNull(photoPath);
        employee.LastModificationTime = _clock.UtcNow;
        employee.LastModifierId = _currentUser.UserId;
        employee.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await _db.SaveChangesAsync(cancellationToken);
        return previousPath;
    }

    public async Task<EmployeeFileDto> AddFileAsync(
        Guid employeeId,
        EmployeeFileUploadData data,
        CancellationToken cancellationToken = default)
    {
        var exists = await _db.Employees.AnyAsync(e => e.Id == employeeId, cancellationToken);
        if (!exists)
        {
            throw new ValidationAppException("Save the employee before uploading files.");
        }

        var file = new EmployeeFile
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeId = employeeId,
            Title = string.IsNullOrWhiteSpace(data.Title) ? data.FileName : data.Title.Trim(),
            DocumentType = TrimOrNull(data.DocumentType),
            FileName = data.FileName.Trim(),
            ContentType = string.IsNullOrWhiteSpace(data.ContentType) ? "application/octet-stream" : data.ContentType,
            FileSize = data.FileSize,
            FileContent = data.Content,
            Remarks = TrimOrNull(data.Remarks),
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        _db.EmployeeFiles.Add(file);
        await _db.SaveChangesAsync(cancellationToken);

        return new EmployeeFileDto(file.Id, file.Title, file.DocumentType, file.FileName,
            file.ContentType, file.FileSize, file.Remarks, file.CreationTime);
    }

    public async Task<EmployeeFileDownloadDto?> GetFileAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        var file = await (
            from item in _db.EmployeeFiles.AsNoTracking()
            join employee in _db.Employees.AsNoTracking() on item.EmployeeId equals employee.Id
            where item.Id == fileId
            select new EmployeeFileDownloadDto(item.Id, item.FileName, item.ContentType, item.FileContent)
        ).FirstOrDefaultAsync(cancellationToken);

        return file;
    }

    public async Task DeleteFileAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        var file = await _db.EmployeeFiles.FirstOrDefaultAsync(x => x.Id == fileId, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeFile), fileId);

        _db.EmployeeFiles.Remove(file);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureEmployeeNoUniqueAsync(
        string employeeNo,
        Guid? exceptId,
        CancellationToken cancellationToken)
    {
        var duplicate = await _db.Employees.AnyAsync(
            e => e.EmployeeNo == employeeNo && (exceptId == null || e.Id != exceptId),
            cancellationToken);

        if (duplicate)
        {
            throw new ValidationAppException($"Employee number '{employeeNo}' already exists.");
        }
    }

    private async Task EnsureReferencesAsync(
        EmployeeInformationRequest request,
        Guid? employeeId,
        CancellationToken cancellationToken)
    {
        await EnsureReferenceAsync(_db.Departments, request.DepartmentId, "department", cancellationToken);
        await EnsureReferenceAsync(_db.Sections, request.SectionId, "section", cancellationToken);
        await EnsureReferenceAsync(_db.Designations, request.DesignationId, "designation", cancellationToken);
        await EnsureReferenceAsync(_db.JobGrades, request.JobGradeId, "job grade", cancellationToken);
        await EnsureReferenceAsync(_db.EmployeeTypes, request.EmployeeTypeId, "employee type", cancellationToken);
        await EnsureReferenceAsync(_db.Shifts, request.ShiftId, "shift", cancellationToken);
        await EnsureReferenceAsync(_db.Branches, request.BranchId, "branch", cancellationToken);

        if (request.ReportingToId.HasValue)
        {
            if (employeeId.HasValue && request.ReportingToId == employeeId)
            {
                throw new ValidationAppException("An employee cannot report to themselves.");
            }

            var reportingExists = await _db.Employees.AnyAsync(e => e.Id == request.ReportingToId, cancellationToken);
            if (!reportingExists)
            {
                throw new ValidationAppException("Select a reporting manager that belongs to your tenant.");
            }
        }
    }

    private static async Task EnsureReferenceAsync<T>(
        DbSet<T> set,
        Guid? id,
        string label,
        CancellationToken cancellationToken) where T : class
    {
        if (id is null)
        {
            return;
        }

        var exists = await set.AnyAsync(x => EF.Property<Guid>(x, "Id") == id.Value, cancellationToken);
        if (!exists)
        {
            throw new ValidationAppException($"Select a {label} that belongs to your tenant.");
        }
    }

    private async Task<string?> GetDesignationNameAsync(Guid? designationId, CancellationToken cancellationToken)
    {
        if (designationId is null)
        {
            return null;
        }

        return await _db.Designations.AsNoTracking()
            .Where(d => d.Id == designationId)
            .Select(d => d.Name)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private void AddChildren(Employee employee, EmployeeInformationRequest request)
    {
        var tenantId = employee.TenantId;
        var now = _clock.UtcNow;
        var actorId = _currentUser.UserId;

        T Init<T>(T child) where T : EmployeeChildEntity
        {
            child.TenantId = tenantId;
            child.EmployeeId = employee.Id;
            child.CreationTime = now;
            child.CreatorId = actorId;
            child.ConcurrencyStamp = Guid.NewGuid().ToString("N");
            return child;
        }

        foreach (var item in request.Educations ?? [])
        {
            if (string.IsNullOrWhiteSpace(item.Qualification) && string.IsNullOrWhiteSpace(item.Institution))
            {
                continue;
            }

            _db.EmployeeEducations.Add(Init(new EmployeeEducation
            {
                Qualification = item.Qualification?.Trim() ?? string.Empty,
                Institution = TrimOrNull(item.Institution),
                FieldOfStudy = TrimOrNull(item.FieldOfStudy),
                Grade = TrimOrNull(item.Grade),
                StartDate = item.StartDate?.Date,
                EndDate = item.EndDate?.Date,
                IsCompleted = item.IsCompleted,
                Remarks = TrimOrNull(item.Remarks)
            }));
        }

        foreach (var item in request.AcademicRecords ?? [])
        {
            if (string.IsNullOrWhiteSpace(item.Examination) && string.IsNullOrWhiteSpace(item.Institution))
            {
                continue;
            }

            _db.EmployeeAcademicRecords.Add(Init(new EmployeeAcademicRecord
            {
                Examination = item.Examination?.Trim() ?? string.Empty,
                BoardOrUniversity = TrimOrNull(item.BoardOrUniversity),
                Institution = TrimOrNull(item.Institution),
                PassingYear = item.PassingYear,
                RollNumber = TrimOrNull(item.RollNumber),
                GradeOrPercentage = TrimOrNull(item.GradeOrPercentage),
                Subjects = TrimOrNull(item.Subjects),
                Remarks = TrimOrNull(item.Remarks)
            }));
        }

        foreach (var item in request.EmploymentRecords ?? [])
        {
            if (string.IsNullOrWhiteSpace(item.CompanyName) && string.IsNullOrWhiteSpace(item.JobTitle))
            {
                continue;
            }

            _db.EmployeeEmploymentRecords.Add(Init(new EmployeeEmploymentRecord
            {
                CompanyName = item.CompanyName?.Trim() ?? string.Empty,
                JobTitle = TrimOrNull(item.JobTitle),
                Department = TrimOrNull(item.Department),
                EmploymentType = TrimOrNull(item.EmploymentType),
                Location = TrimOrNull(item.Location),
                StartDate = item.StartDate?.Date,
                EndDate = item.EndDate?.Date,
                LastSalary = item.LastSalary,
                ReportingTo = TrimOrNull(item.ReportingTo),
                ReasonForLeaving = TrimOrNull(item.ReasonForLeaving),
                IsCurrent = item.IsCurrent,
                Remarks = TrimOrNull(item.Remarks)
            }));
        }

        foreach (var item in request.Parents ?? [])
        {
            if (string.IsNullOrWhiteSpace(item.Name))
            {
                continue;
            }

            _db.EmployeeParents.Add(Init(new EmployeeParent
            {
                Relationship = string.IsNullOrWhiteSpace(item.Relationship) ? "Father" : item.Relationship.Trim(),
                Name = item.Name.Trim(),
                Occupation = TrimOrNull(item.Occupation),
                Organization = TrimOrNull(item.Organization),
                Phone = TrimOrNull(item.Phone),
                Email = TrimOrNull(item.Email),
                Address = TrimOrNull(item.Address),
                NationalId = TrimOrNull(item.NationalId),
                DateOfBirth = item.DateOfBirth?.Date,
                IsPrimary = item.IsPrimary,
                Remarks = TrimOrNull(item.Remarks)
            }));
        }

        foreach (var item in request.JobResponsibilities ?? [])
        {
            if (string.IsNullOrWhiteSpace(item.Title) && string.IsNullOrWhiteSpace(item.Description))
            {
                continue;
            }

            _db.EmployeeJobResponsibilities.Add(Init(new EmployeeJobResponsibility
            {
                Title = item.Title?.Trim() ?? string.Empty,
                Description = TrimOrNull(item.Description),
                Kpi = TrimOrNull(item.Kpi),
                Priority = TrimOrNull(item.Priority),
                StartDate = item.StartDate?.Date,
                EndDate = item.EndDate?.Date,
                IsCurrent = item.IsCurrent,
                Remarks = TrimOrNull(item.Remarks)
            }));
        }

        foreach (var item in request.SalaryDetails ?? [])
        {
            var isEmpty = item.EffectiveDate is null &&
                item.BasicSalary is null && item.HouseAllowance is null &&
                item.MedicalAllowance is null && item.TransportAllowance is null &&
                item.OtherAllowance is null && item.GrossSalary is null &&
                item.TaxAmount is null && item.OtherDeductions is null && item.NetSalary is null;
            if (isEmpty)
            {
                continue;
            }

            _db.EmployeeSalaryDetails.Add(Init(new EmployeeSalaryDetail
            {
                EffectiveDate = item.EffectiveDate?.Date,
                BasicSalary = item.BasicSalary,
                HouseAllowance = item.HouseAllowance,
                MedicalAllowance = item.MedicalAllowance,
                TransportAllowance = item.TransportAllowance,
                OtherAllowance = item.OtherAllowance,
                GrossSalary = item.GrossSalary,
                TaxAmount = item.TaxAmount,
                OtherDeductions = item.OtherDeductions,
                NetSalary = item.NetSalary,
                Currency = string.IsNullOrWhiteSpace(item.Currency) ? "USD" : item.Currency.Trim().ToUpperInvariant(),
                PayFrequency = TrimOrNull(item.PayFrequency),
                PaymentMethod = TrimOrNull(item.PaymentMethod),
                Notes = TrimOrNull(item.Notes)
            }));
        }

        foreach (var item in request.Children ?? [])
        {
            if (string.IsNullOrWhiteSpace(item.Name))
            {
                continue;
            }

            _db.EmployeeChildren.Add(Init(new EmployeeChild
            {
                Name = item.Name.Trim(),
                Gender = TrimOrNull(item.Gender),
                DateOfBirth = item.DateOfBirth?.Date,
                SchoolOrOccupation = TrimOrNull(item.SchoolOrOccupation),
                NationalId = TrimOrNull(item.NationalId),
                IsDependent = item.IsDependent,
                Remarks = TrimOrNull(item.Remarks)
            }));
        }

        foreach (var item in request.EmergencyContacts ?? [])
        {
            if (string.IsNullOrWhiteSpace(item.Name))
            {
                continue;
            }

            _db.EmployeeEmergencyContacts.Add(Init(new EmployeeEmergencyContact
            {
                Name = item.Name.Trim(),
                Relationship = TrimOrNull(item.Relationship),
                Phone = TrimOrNull(item.Phone),
                AlternatePhone = TrimOrNull(item.AlternatePhone),
                Email = TrimOrNull(item.Email),
                Address = TrimOrNull(item.Address),
                IsPrimary = item.IsPrimary,
                Remarks = TrimOrNull(item.Remarks)
            }));
        }
    }

    private static bool HasSalaryDetails(EmployeeInformationRequest request) =>
        (request.SalaryDetails ?? []).Any(item =>
            item.EffectiveDate is not null ||
            item.BasicSalary is not null ||
            item.HouseAllowance is not null ||
            item.MedicalAllowance is not null ||
            item.TransportAllowance is not null ||
            item.OtherAllowance is not null ||
            item.GrossSalary is not null ||
            item.TaxAmount is not null ||
            item.OtherDeductions is not null ||
            item.NetSalary is not null);

    private Task<decimal?> GetLatestSalaryDetailBasicAsync(Guid employeeId, CancellationToken cancellationToken) =>
        _db.EmployeeSalaryDetails
            .AsNoTracking()
            .Where(x => x.EmployeeId == employeeId)
            .OrderByDescending(x => x.EffectiveDate ?? DateTime.MinValue)
            .ThenByDescending(x => x.CreationTime)
            .Select(x => x.BasicSalary)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task ReplaceChildrenAsync(
        Employee employee,
        EmployeeInformationRequest request,
        CancellationToken cancellationToken,
        bool removeFiles = false)
    {
        var id = employee.Id;

        var educations = await _db.EmployeeEducations.Where(x => x.EmployeeId == id).ToListAsync(cancellationToken);
        _db.EmployeeEducations.RemoveRange(educations);

        var academicRecords = await _db.EmployeeAcademicRecords.Where(x => x.EmployeeId == id).ToListAsync(cancellationToken);
        _db.EmployeeAcademicRecords.RemoveRange(academicRecords);

        var employmentRecords = await _db.EmployeeEmploymentRecords.Where(x => x.EmployeeId == id).ToListAsync(cancellationToken);
        _db.EmployeeEmploymentRecords.RemoveRange(employmentRecords);

        var parents = await _db.EmployeeParents.Where(x => x.EmployeeId == id).ToListAsync(cancellationToken);
        _db.EmployeeParents.RemoveRange(parents);

        var responsibilities = await _db.EmployeeJobResponsibilities.Where(x => x.EmployeeId == id).ToListAsync(cancellationToken);
        _db.EmployeeJobResponsibilities.RemoveRange(responsibilities);

        var salaries = await _db.EmployeeSalaryDetails.Where(x => x.EmployeeId == id).ToListAsync(cancellationToken);
        _db.EmployeeSalaryDetails.RemoveRange(salaries);

        var children = await _db.EmployeeChildren.Where(x => x.EmployeeId == id).ToListAsync(cancellationToken);
        _db.EmployeeChildren.RemoveRange(children);

        var emergencyContacts = await _db.EmployeeEmergencyContacts.Where(x => x.EmployeeId == id).ToListAsync(cancellationToken);
        _db.EmployeeEmergencyContacts.RemoveRange(emergencyContacts);

        AddChildren(employee, request);

        if (removeFiles)
        {
            var files = await _db.EmployeeFiles.Where(x => x.EmployeeId == id).ToListAsync(cancellationToken);
            _db.EmployeeFiles.RemoveRange(files);
        }
    }

    private static void Apply(Employee employee, EmployeeInformationRequest request)
    {
        employee.EmployeeNo = request.EmployeeNo.Trim();
        employee.FirstName = request.FirstName.Trim();
        employee.MiddleName = TrimOrNull(request.MiddleName);
        employee.LastName = request.LastName.Trim();
        employee.PreferredName = TrimOrNull(request.PreferredName);
        employee.DateOfBirth = request.DateOfBirth?.Date;
        employee.Gender = TrimOrNull(request.Gender);
        employee.MaritalStatus = TrimOrNull(request.MaritalStatus);
        employee.BloodGroup = TrimOrNull(request.BloodGroup);
        employee.Nationality = TrimOrNull(request.Nationality);
        employee.Religion = TrimOrNull(request.Religion);
        employee.NationalId = TrimOrNull(request.NationalId);
        employee.PassportNumber = TrimOrNull(request.PassportNumber);
        employee.PassportExpiryDate = request.PassportExpiryDate?.Date;

        employee.Email = request.Email.Trim();
        employee.PersonalEmail = TrimOrNull(request.PersonalEmail);
        employee.PhoneNumber = TrimOrNull(request.PhoneNumber);
        employee.AlternatePhone = TrimOrNull(request.AlternatePhone);
        employee.PresentAddress = TrimOrNull(request.PresentAddress);
        employee.PresentCity = TrimOrNull(request.PresentCity);
        employee.PresentState = TrimOrNull(request.PresentState);
        employee.PresentPostalCode = TrimOrNull(request.PresentPostalCode);
        employee.PresentCountry = TrimOrNull(request.PresentCountry);
        employee.PermanentAddress = TrimOrNull(request.PermanentAddress);
        employee.PermanentCity = TrimOrNull(request.PermanentCity);
        employee.PermanentState = TrimOrNull(request.PermanentState);
        employee.PermanentPostalCode = TrimOrNull(request.PermanentPostalCode);
        employee.PermanentCountry = TrimOrNull(request.PermanentCountry);
        employee.WorkLocation = TrimOrNull(request.WorkLocation);

        employee.DepartmentId = request.DepartmentId;
        employee.SectionId = request.SectionId;
        employee.DesignationId = request.DesignationId;
        employee.JobGradeId = request.JobGradeId;
        employee.EmployeeTypeId = request.EmployeeTypeId;
        employee.ShiftId = request.ShiftId;
        employee.BranchId = request.BranchId;
        employee.ReportingToId = request.ReportingToId;
        employee.JoinedOn = request.JoinedOn.Date;
        employee.ConfirmationDate = request.ConfirmationDate?.Date;
        employee.ProbationEndDate = request.ProbationEndDate?.Date;
        employee.ContractStartDate = request.ContractStartDate?.Date;
        employee.ContractEndDate = request.ContractEndDate?.Date;
        employee.ResignationDate = request.ResignationDate?.Date;
        employee.TerminationDate = request.TerminationDate?.Date;
        employee.TerminationReason = TrimOrNull(request.TerminationReason);
        employee.EmploymentStatus = string.IsNullOrWhiteSpace(request.EmploymentStatus)
            ? "Active"
            : request.EmploymentStatus.Trim();
        employee.MonthlySalary = request.MonthlySalary.HasValue
            ? PayrollCalculator.Round2(request.MonthlySalary.Value)
            : null;
        employee.IsActive = request.IsActive;

        employee.BankName = TrimOrNull(request.BankName);
        employee.BankAccountTitle = TrimOrNull(request.BankAccountTitle);
        employee.BankAccountNumber = TrimOrNull(request.BankAccountNumber);
        employee.BankBranch = TrimOrNull(request.BankBranch);
        employee.BankRoutingNumber = TrimOrNull(request.BankRoutingNumber);
        employee.BankSwiftCode = TrimOrNull(request.BankSwiftCode);
        employee.BankIban = TrimOrNull(request.BankIban);
        employee.TaxIdentifier = TrimOrNull(request.TaxIdentifier);
        employee.SocialSecurityNumber = TrimOrNull(request.SocialSecurityNumber);
        employee.ProvidentFundNumber = TrimOrNull(request.ProvidentFundNumber);
        employee.PensionNumber = TrimOrNull(request.PensionNumber);
        employee.HealthInsuranceProvider = TrimOrNull(request.HealthInsuranceProvider);
        employee.HealthInsurancePolicyNumber = TrimOrNull(request.HealthInsurancePolicyNumber);
        employee.HealthInsuranceExpiryDate = request.HealthInsuranceExpiryDate?.Date;
        employee.Remarks = TrimOrNull(request.Remarks);
    }

    private static string BuildFullName(string firstName, string? middleName, string lastName)
    {
        var parts = new[] { firstName, middleName, lastName }
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .Select(part => part!.Trim());
        return string.Join(" ", parts);
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
