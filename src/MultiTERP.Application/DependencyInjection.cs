using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Application.Administration.Interfaces;
using MultiTERP.Application.Administration.Services;
using MultiTERP.Application.Common.Behaviors;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Security;
using MultiTERP.Application.CRM.Interfaces;
using MultiTERP.Application.CRM.Services;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Services;

namespace MultiTERP.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<ITenantManagementService, TenantManagementService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IAuditService, AuditService>();

        services.AddScoped<ICustomerTypeService, CustomerTypeService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<ILeadService, LeadService>();
        services.AddScoped<IOpportunityService, OpportunityService>();

        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IEmployeeService, EmployeeService>();

        return services;
    }
}
