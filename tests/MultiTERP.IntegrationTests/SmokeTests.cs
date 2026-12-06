using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MultiTERP.Infrastructure.Persistence;
using MultiTERP.Infrastructure.Persistence.Interceptors;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class SmokeTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public SmokeTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_page_is_public()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/Account/Login");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("MultiTERP", html);
        Assert.Contains("Tenant code", html);
    }

    [Fact]
    public async Task Host_can_login_and_open_the_tenant_console()
    {
        using var client = _factory.CreateClient();
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");

        var response = await PostLoginAsync(client, token, "host@multiterp.local", "Host@12345", tenantSlug: null);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("/Administration/Tenants", response.RequestMessage?.RequestUri?.AbsolutePath);
        Assert.Contains("Tenant directory", html);
    }

    [Fact]
    public async Task Tenant_user_sees_only_own_tenant_crm_data()
    {
        using var client = _factory.CreateClient();
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");

        await PostLoginAsync(client, token, "user@acme.local", "User@12345", tenantSlug: "acme");

        var response = await client.GetAsync("/CRM/Customers");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Northwind Traders", html);
        Assert.DoesNotContain("Globex Logistics", html);
    }

    [Fact]
    public async Task Tenant_user_cannot_open_host_console()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, token, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var response = await client.GetAsync("/Administration/Tenants");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("AccessDenied", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Tenant_admin_can_open_every_module_page_and_permission_matrix()
    {
        using var client = _factory.CreateClient();
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, token, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var pages = new[]
        {
            "/",
            "/CRM/Customers",
            "/CRM/Leads",
            "/CRM/Opportunities",
            "/HRM/Employees",
            "/HRM/Departments",
            "/Administration/Users"
        };

        foreach (var page in pages)
        {
            var response = await client.GetAsync(page);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var usersHtml = await client.GetStringAsync("/Administration/Users");
        var userId = ExtractUserId(usersHtml, "user@acme.local");
        Assert.False(string.IsNullOrWhiteSpace(userId));
        Assert.Contains("action=\"/Account/Logout\"", usersHtml);
        Assert.Contains("class=\"breadcrumbs\"", usersHtml);

        var matrixResponse = await client.GetAsync($"/Administration/Permissions/Edit?userId={userId}");
        var matrixHtml = await matrixResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, matrixResponse.StatusCode);
        Assert.Contains("Effective", matrixHtml);
        Assert.Contains("CRM.Customers", matrixHtml);
    }

    [Fact]
    public async Task Host_can_open_a_tenant_access_matrix()
    {
        using var client = _factory.CreateClient();
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, token, "host@multiterp.local", "Host@12345", tenantSlug: null);

        var tenantsHtml = await client.GetStringAsync("/Administration/Tenants");
        var match = Regex.Match(tenantsHtml, "/Administration/Tenants/Access/([0-9a-fA-F-]{36})");
        if (!match.Success)
        {
            match = Regex.Match(tenantsHtml, "Access\\?id=([0-9a-fA-F-]{36})");
        }

        Assert.True(match.Success, "No tenant access link was rendered.");

        var response = await client.GetAsync($"/Administration/Tenants/Access/{match.Groups[1].Value}");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Host grants", html);
        Assert.Contains("CRM", html);
    }

    [Fact]
    public async Task Tenant_admin_can_grant_update_and_standard_user_receives_it()
    {
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var adminToken = await GetAntiforgeryTokenAsync(adminClient, "/Account/Login");
        await PostLoginAsync(adminClient, adminToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var usersHtml = await adminClient.GetStringAsync("/Administration/Users");
        var userId = ExtractUserId(usersHtml, "user@acme.local");
        Assert.False(string.IsNullOrWhiteSpace(userId));

        var matrixUrl = $"/Administration/Permissions/Edit?userId={userId}";
        var matrixToken = await GetAntiforgeryTokenAsync(adminClient, matrixUrl);

        var form = new Dictionary<string, string>
        {
            ["UserId"] = userId,
            ["DisplayName"] = "Acme Sales User",
            ["Email"] = "user@acme.local",
            ["Rows[0].PageKey"] = "CRM.Customers",
            ["Rows[0].CanCreate"] = "true",
            ["Rows[0].CanRead"] = "true",
            ["Rows[0].CanUpdate"] = "true",
            ["Rows[0].CanDelete"] = "false",
            ["__RequestVerificationToken"] = matrixToken
        };

        var save = await adminClient.PostAsync(matrixUrl, new FormUrlEncodedContent(form));
        Assert.Equal(HttpStatusCode.Redirect, save.StatusCode);
        Assert.Contains("/Administration/Users", save.Headers.Location?.OriginalString ?? string.Empty);

        using var userClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var userToken = await GetAntiforgeryTokenAsync(userClient, "/Account/Login");
        await PostLoginAsync(userClient, userToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var customersHtml = await userClient.GetStringAsync("/CRM/Customers");
        Assert.Contains("Edit", customersHtml);

        var deleteAttempt = await userClient.PostAsync(
            $"/CRM/Customers/Delete/{Guid.NewGuid()}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] =
                    await GetAntiforgeryTokenAsync(userClient, "/CRM/Customers")
            }));

        Assert.Equal(HttpStatusCode.Redirect, deleteAttempt.StatusCode);
        Assert.Contains(
            "AccessDenied",
            deleteAttempt.Headers.Location?.OriginalString ?? string.Empty);
    }

    [Fact]
    public async Task Host_can_create_a_tenant_with_module_grants()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "host@multiterp.local", "Host@12345", tenantSlug: null);

        var createToken = await GetAntiforgeryTokenAsync(client, "/Administration/Tenants/Create");
        var form = new Dictionary<string, string>
        {
            ["Name"] = "Initech",
            ["Slug"] = "initech",
            ["Plan"] = "Standard",
            ["AdminDisplayName"] = "Bill Lumbergh",
            ["AdminEmail"] = "admin@initech.local",
            ["AdminPassword"] = "Initech@12345",
            ["EnabledModules"] = "CRM",
            ["__RequestVerificationToken"] = createToken
        };

        var response = await client.PostAsync("/Administration/Tenants/Create", new FormUrlEncodedContent(form));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Administration/Tenants", response.Headers.Location?.OriginalString ?? string.Empty);

        var tenantsHtml = await client.GetStringAsync("/Administration/Tenants");
        Assert.Contains("Initech", tenantsHtml);

        using var newTenantClient = _factory.CreateClient();
        var tenantLoginToken = await GetAntiforgeryTokenAsync(newTenantClient, "/Account/Login");
        var login = await PostLoginAsync(
            newTenantClient, tenantLoginToken, "admin@initech.local", "Initech@12345", tenantSlug: "initech");

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal("/", login.RequestMessage?.RequestUri?.AbsolutePath);
    }

    [Fact]
    public async Task Area_roots_redirect_instead_of_returning_404()
    {
        using var hostClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var hostToken = await GetAntiforgeryTokenAsync(hostClient, "/Account/Login");
        await PostLoginAsync(hostClient, hostToken, "host@multiterp.local", "Host@12345", tenantSlug: null);

        var hostArea = await hostClient.GetAsync("/Administration");
        Assert.Equal(HttpStatusCode.Redirect, hostArea.StatusCode);
        Assert.Contains("/Administration/Tenants", hostArea.Headers.Location?.OriginalString ?? string.Empty);

        using var tenantClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var tenantToken = await GetAntiforgeryTokenAsync(tenantClient, "/Account/Login");
        await PostLoginAsync(tenantClient, tenantToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var tenantArea = await tenantClient.GetAsync("/Administration");
        Assert.Equal(HttpStatusCode.Redirect, tenantArea.StatusCode);
        Assert.Contains("/Administration/Users", tenantArea.Headers.Location?.OriginalString ?? string.Empty);

        var crmArea = await tenantClient.GetAsync("/CRM");
        Assert.Equal(HttpStatusCode.Redirect, crmArea.StatusCode);
        Assert.Contains("/CRM/Customers", crmArea.Headers.Location?.OriginalString ?? string.Empty);
    }

    private static string ExtractUserId(string html, string email)
    {
        var match = Regex.Match(
            html,
            Regex.Escape(email) + ".*?Permissions/Edit\\?userId=([0-9a-fA-F-]{36})",
            RegexOptions.Singleline);
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var match = Regex.Match(
            html,
            "__RequestVerificationToken.*?value=\"([^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        Assert.True(match.Success, "Antiforgery token was not rendered on the login page.");
        return match.Groups[1].Value;
    }

    private static async Task<HttpResponseMessage> PostLoginAsync(
        HttpClient client,
        string token,
        string email,
        string password,
        string? tenantSlug)
    {
        var form = new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["TenantSlug"] = tenantSlug ?? string.Empty,
            ["RememberMe"] = "true",
            ["ReturnUrl"] = string.Empty,
            ["__RequestVerificationToken"] = token
        };

        return await client.PostAsync("/Account/Login", new FormUrlEncodedContent(form));
    }
}

public sealed class MultiTerpAppFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"multiterp-integration-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Program.cs reads the connection string while registering services, before
        // ConfigureAppConfiguration is applied. Re-register the DbContext with the
        // test database instead so every test run starts from a clean, isolated file.
        builder.ConfigureTestServices(services =>
        {
            var descriptors = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>) ||
                            d.ServiceType == typeof(ApplicationDbContext))
                .ToList();

            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
            {
                options.UseSqlite($"Data Source={_databasePath}");
                options.AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        try
        {
            SqliteConnection.ClearAllPools();

            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }

            var wal = _databasePath + "-wal";
            var shm = _databasePath + "-shm";
            if (File.Exists(wal)) File.Delete(wal);
            if (File.Exists(shm)) File.Delete(shm);
        }
        catch (IOException)
        {
            // Best-effort cleanup for test databases.
        }
        catch (UnauthorizedAccessException)
        {
            // Best-effort cleanup for test databases.
        }
    }
}
