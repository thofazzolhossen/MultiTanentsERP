using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Security;
using MultiTERP.Infrastructure.Identity;
using MultiTERP.Infrastructure.Persistence;
using MultiTERP.Infrastructure.Persistence.Interceptors;
using MultiTERP.Infrastructure.Repositories;
using MultiTERP.Infrastructure.Services;

namespace MultiTERP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
                               ?? "Server=(localdb)\\MSSQLLocalDB;Database=MultiTERP_App;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<ITenantContextSetter>(sp => sp.GetRequiredService<TenantContext>());

        services.AddScoped<AuditableEntityInterceptor>();

        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            options.UseSqlServer(connectionString);
            options.AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<ITenantStore, TenantStore>();

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        return services;
    }
}
