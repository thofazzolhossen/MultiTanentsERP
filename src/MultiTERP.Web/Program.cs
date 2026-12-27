using System.IO.Compression;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using MultiTERP.Application;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Infrastructure;
using MultiTERP.Infrastructure.Persistence;
using MultiTERP.Shared.Constants;
using MultiTERP.Web.Filters;
using MultiTERP.Web.Middleware;
using MultiTERP.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<NavigationService>();
builder.Services.AddScoped<IImageStorageService, ImageStorageService>();
builder.Services.AddScoped<ILeaveDocumentStorage, LeaveDocumentStorage>();

builder.Services.Configure<MultiTERP.Application.Automation.FacebookMessengerOptions>(
    builder.Configuration.GetSection(MultiTERP.Application.Automation.FacebookMessengerOptions.SectionName));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services
    .AddControllersWithViews(options =>
    {
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        options.Filters.Add<AppExceptionFilter>();
    });

// Grid bundles and grid JSON are large; compress them on the wire.
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
    options.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(options =>
    options.Level = CompressionLevel.Fastest);

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.Name = "MultiTERP.Auth";
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AppPolicies.HostOnly, policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim(AppClaimTypes.IsHost, "true"));
});

var app = builder.Build();

if (!app.Environment.IsEnvironment("Testing"))
{
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    app.UseHttpsRedirection();
}

// Hot Reload injects its browser-tools script into HTML responses; response
// compression can corrupt those responses in Development and leave pages blank.
// Keep compression enabled for non-Development environments.
if (!app.Environment.IsDevelopment())
{
    app.UseResponseCompression();
}

// Never reuse stale HTML that points at an old hashed script bundle.
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        if (context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true)
        {
            context.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
            context.Response.Headers.Pragma = "no-cache";
            context.Response.Headers.Expires = "0";
        }

        return Task.CompletedTask;
    });

    await next();
});

// Quietly absorb cancellations caused by the browser going away (grid reloads,
// page navigation) so they are not reported as unhandled SQL/transport errors.
app.UseMiddleware<ClientDisconnectMiddleware>();

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

var seedDemoData = app.Configuration.GetValue("Database:SeedDemoData", true);
await DatabaseInitializer.InitializeAsync(app.Services, seedDemoData);

app.Run();

public partial class Program;
