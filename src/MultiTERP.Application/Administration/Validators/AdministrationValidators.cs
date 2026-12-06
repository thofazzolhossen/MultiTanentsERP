using FluentValidation;
using MultiTERP.Application.Administration.DTOs;

namespace MultiTERP.Application.Administration.Validators;

public sealed class CreateTenantRequestValidator : AbstractValidator<CreateTenantRequest>
{
    public CreateTenantRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Slug)
            .NotEmpty()
            .MaximumLength(60)
            .Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$")
            .WithMessage("Tenant code may contain lowercase letters, numbers and single dashes.");
        RuleFor(x => x.AdminDisplayName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.AdminEmail).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.AdminPassword).NotEmpty().MinimumLength(8).MaximumLength(128);
        RuleFor(x => x.EnabledModules).NotNull();
    }
}

public sealed class CreateTenantUserRequestValidator : AbstractValidator<CreateTenantUserRequest>
{
    public CreateTenantUserRequestValidator()
    {
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
        RuleFor(x => x.TenantSlug).MaximumLength(60);
    }
}

public sealed class SaveTenantAccessRequestValidator : AbstractValidator<SaveTenantAccessRequest>
{
    public SaveTenantAccessRequestValidator()
    {
        RuleFor(x => x.TenantId).NotEmpty();
    }
}

public sealed class SaveUserPermissionsRequestValidator : AbstractValidator<SaveUserPermissionsRequest>
{
    public SaveUserPermissionsRequestValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleForEach(x => x.Rows).ChildRules(row =>
        {
            row.RuleFor(r => r.PageKey).NotEmpty();
        });
    }
}
