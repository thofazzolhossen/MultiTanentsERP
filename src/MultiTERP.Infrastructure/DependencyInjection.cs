using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.Common.Models;
using MultiTERP.Application.Reporting;
using MultiTERP.Application.Automation;
using MultiTERP.Application.Common.Security;
using MultiTERP.Application.CRM;
using MultiTERP.Application.Sales;
using MultiTERP.Infrastructure.Automation;
using MultiTERP.Infrastructure.Documents;
using MultiTERP.Infrastructure.Identity;
using MultiTERP.Infrastructure.Persistence;
using MultiTERP.Infrastructure.Persistence.Interceptors;
using MultiTERP.Infrastructure.Reporting;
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
                               ?? "Server=(localdb)\\MSSQLLocalDB;Database=MultiTERP_App;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;ConnectRetryCount=3;ConnectRetryInterval=5";

        var commandTimeoutSeconds = 120;
        if (int.TryParse(
                configuration["Database:CommandTimeoutSeconds"],
                out var configuredCommandTimeout) &&
            configuredCommandTimeout > 0)
        {
            commandTimeoutSeconds = configuredCommandTimeout;
        }

        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<ITenantContextSetter>(sp => sp.GetRequiredService<TenantContext>());

        services.AddScoped<AuditableEntityInterceptor>();

        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            options.UseSqlServer(connectionString, sqlServer =>
            {
                // SQL LocalDB can stop while idle and pooled connections can be
                // dropped mid-query (transport-level error, "Physical connection
                // is not usable"). Retry transient failures instead of failing
                // the request; 19 covers the physical-connection error.
                sqlServer.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: new[] { 19 });
                // Large tenant registers can take longer than the 30s default
                // on LocalDB or shared SQL instances; avoid surfacing a raw
                // "Execution Timeout Expired" error to the user.
                sqlServer.CommandTimeout(commandTimeoutSeconds);
            });
            options.AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<ITenantStore, TenantStore>();

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        services.AddSingleton<ISalesDocumentPdfRenderer, SalesDocumentPdfRenderer>();
        services.AddSingleton<ISalesInvoicePdfRenderer, SalesInvoicePdfRenderer>();

        // Free, shared report renderers used by the global top-bar report menu.
        services.AddSingleton<IReportDocumentRenderer, PdfReportRenderer>();
        services.AddSingleton<IReportDocumentRenderer, ExcelReportRenderer>();
        services.AddSingleton<IReportDocumentRenderer, WordReportRenderer>();
        services.AddSingleton<IReportDocumentRenderer, CsvReportRenderer>();
        services.AddScoped<SalesDocumentDeliveryService>();
        services.AddScoped<ISalesDocumentDeliveryService>(sp => sp.GetRequiredService<SalesDocumentDeliveryService>());
        services.AddScoped<ISalesInvoiceDeliveryService>(sp => sp.GetRequiredService<SalesDocumentDeliveryService>());

        services.AddSingleton<IFacebookGraphClient, FacebookGraphClient>();
        services.AddSingleton<IFacebookAttachmentStorage, LocalFacebookAttachmentStorage>();

        return services;
    }
}
