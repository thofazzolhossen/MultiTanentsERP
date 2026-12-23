using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;
using MultiTERP.Web.Services;

namespace MultiTERP.Web.Areas.HRM.Controllers;

[Area("HRM")]
[Authorize]
[RequireModule(ModuleKeys.Hrm)]
public sealed class EmployeeNomineeController : BaseController
{
    private const string PhotoFolder = "nominee";

    private readonly IEmployeeNomineeService _nominees;
    private readonly IPermissionService _permissions;
    private readonly IValidator<EmployeeNomineeRequest> _validator;
    private readonly IImageStorageService _images;

    public EmployeeNomineeController(
        IEmployeeNomineeService nominees,
        IPermissionService permissions,
        IValidator<EmployeeNomineeRequest> validator,
        IImageStorageService images)
    {
        _nominees = nominees;
        _permissions = permissions;
        _validator = validator;
        _images = images;
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeNominee, CrudAction.Read)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await SetActionFlagsAsync(cancellationToken);
        return View("Index");
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeNominee, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var rows = await _nominees.GetAllAsync(cancellationToken);
        return Json(rows);
    }

    [HttpGet]
    [RequirePermission(PageKeys.HrmEmployeeNominee, CrudAction.Read)]
    public async Task<IActionResult> Lookups(CancellationToken cancellationToken)
    {
        var lookups = await _nominees.GetLookupsAsync(cancellationToken);
        return Json(lookups);
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeNominee, CrudAction.Create)]
    public async Task<IActionResult> Create(
        EmployeeNomineeRequest request,
        IFormFile? photo,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var imageError = _images.Validate(photo);
        if (imageError is not null)
        {
            return ActionError(imageError);
        }

        string? savedPath = null;
        try
        {
            savedPath = await _images.SaveAsync(photo, PhotoFolder, cancellationToken);
            var created = await _nominees.CreateAsync(request, savedPath, cancellationToken);
            return Json(new { success = true, message = "Employee nominee created.", data = created });
        }
        catch (ValidationAppException exception)
        {
            _images.Delete(savedPath, PhotoFolder);
            return ActionError(string.Join(" ", exception.Errors));
        }
        catch
        {
            _images.Delete(savedPath, PhotoFolder);
            throw;
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeNominee, CrudAction.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        EmployeeNomineeRequest request,
        IFormFile? photo,
        CancellationToken cancellationToken)
    {
        if (!await ValidateAsync(_validator, request, cancellationToken))
        {
            return ValidationError();
        }

        var imageError = _images.Validate(photo);
        if (imageError is not null)
        {
            return ActionError(imageError);
        }

        string? savedPath = null;
        try
        {
            savedPath = await _images.SaveAsync(photo, PhotoFolder, cancellationToken);
            var previousPath = await _nominees.UpdateAsync(id, request, savedPath, cancellationToken);
            var photoChanged = !string.IsNullOrWhiteSpace(savedPath) || request.RemovePhoto;
            if (photoChanged &&
                !string.IsNullOrWhiteSpace(previousPath) &&
                !string.Equals(previousPath, savedPath, StringComparison.OrdinalIgnoreCase))
            {
                _images.Delete(previousPath, PhotoFolder);
            }

            return Json(new { success = true, message = "Employee nominee updated." });
        }
        catch (ValidationAppException exception)
        {
            _images.Delete(savedPath, PhotoFolder);
            return ActionError(string.Join(" ", exception.Errors));
        }
        catch (NotFoundException)
        {
            _images.Delete(savedPath, PhotoFolder);
            throw;
        }
        catch
        {
            _images.Delete(savedPath, PhotoFolder);
            throw;
        }
    }

    [HttpPost]
    [RequirePermission(PageKeys.HrmEmployeeNominee, CrudAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        string? photoPath;
        try
        {
            photoPath = await _nominees.DeleteAsync(id, cancellationToken);
            _images.Delete(photoPath, PhotoFolder);
        }
        catch (ValidationAppException exception)
        {
            return ActionError(string.Join(" ", exception.Errors));
        }

        return Json(new { success = true, message = "Employee nominee deleted." });
    }

    private IActionResult ActionError(string message) =>
        BadRequest(new
        {
            success = false,
            message,
            errors = new Dictionary<string, string[]> { ["Form"] = [message] }
        });

    private IActionResult ValidationError()
    {
        var errors = ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray());

        return BadRequest(new
        {
            success = false,
            message = "Please fix the highlighted fields.",
            errors
        });
    }

    private async Task SetActionFlagsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await _permissions.GetSnapshotAsync(CurrentUserId, cancellationToken);
        ViewBag.CanCreate = snapshot.Can(PageKeys.HrmEmployeeNominee, CrudAction.Create);
        ViewBag.CanUpdate = snapshot.Can(PageKeys.HrmEmployeeNominee, CrudAction.Update);
        ViewBag.CanDelete = snapshot.Can(PageKeys.HrmEmployeeNominee, CrudAction.Delete);
    }
}
