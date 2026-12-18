using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MultiTERP.IntegrationTests;

public sealed class ChartOfAccountsTests : IClassFixture<MultiTerpAppFactory>
{
    private readonly MultiTerpAppFactory _factory;

    public ChartOfAccountsTests(MultiTerpAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Tenant_admin_can_manage_chart_of_accounts_with_parent_rules()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "admin@acme.local", "Tenant@12345", tenantSlug: "acme");

        var pageResponse = await client.GetAsync("/Accounts/ChartOfAccounts");
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("id=\"ChartOfAccountsGrid\"", pageHtml);
        Assert.Contains("ChartOfAccounts.js", pageHtml);
        Assert.Contains("chartOfAccountModal", pageHtml);
        Assert.Contains("data-can-create=\"true\"", pageHtml);
        Assert.Contains("data-can-update=\"true\"", pageHtml);
        Assert.Contains("data-can-delete=\"true\"", pageHtml);
        Assert.Contains("href=\"/Accounts/ChartOfAccounts\"", pageHtml);
        Assert.Contains("data-list-url=\"/Accounts/ChartOfAccounts/List\"", pageHtml);
        Assert.Contains("data-create-url=\"/Accounts/ChartOfAccounts/Create\"", pageHtml);
        Assert.Contains("data-update-url=\"/Accounts/ChartOfAccounts/Update/__id__\"", pageHtml);
        Assert.Contains("data-delete-url=\"/Accounts/ChartOfAccounts/Delete/__id__\"", pageHtml);

        var list = await GetAccountsAsync(client);
        var seededAssets = list.First(account => account.GetProperty("code").GetString() == "1000");
        var assetsId = seededAssets.GetProperty("id").GetGuid();
        Assert.Equal("Assets", seededAssets.GetProperty("name").GetString());
        Assert.Equal(1, seededAssets.GetProperty("accountType").GetInt32());
        Assert.Equal("Debit", seededAssets.GetProperty("normalBalance").GetString());
        Assert.Equal(2, seededAssets.GetProperty("childCount").GetInt32());

        var token = await GetAntiforgeryTokenAsync(client, "/Accounts/ChartOfAccounts");

        var create = await client.PostAsync(
            "/Accounts/ChartOfAccounts/Create",
            Form(new Dictionary<string, string>
            {
                ["Code"] = "1150",
                ["Name"] = "Petty Cash",
                ["AccountType"] = "1",
                ["ParentAccountId"] = assetsId.ToString(),
                ["Description"] = "Cash float held on site",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Assert.True(createJson.RootElement.GetProperty("success").GetBoolean());
        var created = createJson.RootElement.GetProperty("data");
        var createdId = created.GetProperty("id").GetGuid();
        Assert.Equal("1150", created.GetProperty("code").GetString());
        Assert.Equal("Petty Cash", created.GetProperty("name").GetString());
        Assert.Equal("Asset", created.GetProperty("accountTypeLabel").GetString());
        Assert.Equal("Debit", created.GetProperty("normalBalance").GetString());
        Assert.Equal(assetsId, created.GetProperty("parentAccountId").GetGuid());
        Assert.Equal("1000", created.GetProperty("parentAccountCode").GetString());
        Assert.Equal("Assets", created.GetProperty("parentAccountName").GetString());
        Assert.True(created.GetProperty("isActive").GetBoolean());

        using var loaded = JsonDocument.Parse(
            await client.GetStringAsync($"/Accounts/ChartOfAccounts/Get/{createdId}"));
        Assert.Equal("Petty Cash", loaded.RootElement.GetProperty("name").GetString());

        var duplicate = await client.PostAsync(
            "/Accounts/ChartOfAccounts/Create",
            Form(new Dictionary<string, string>
            {
                ["Code"] = " 1150 ",
                ["Name"] = "Duplicate Petty Cash",
                ["AccountType"] = "1",
                ["ParentAccountId"] = assetsId.ToString(),
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        using var duplicateJson = JsonDocument.Parse(await duplicate.Content.ReadAsStringAsync());
        Assert.False(duplicateJson.RootElement.GetProperty("success").GetBoolean());
        Assert.Contains("already exists", duplicateJson.RootElement.GetProperty("message").GetString());

        var liabilityRoot = (await GetAccountsAsync(client))
            .First(account => account.GetProperty("code").GetString() == "2000");
        var mismatchedParent = await client.PostAsync(
            "/Accounts/ChartOfAccounts/Create",
            Form(new Dictionary<string, string>
            {
                ["Code"] = "1160",
                ["Name"] = "Wrong parent type",
                ["AccountType"] = "1",
                ["ParentAccountId"] = liabilityRoot.GetProperty("id").GetGuid().ToString(),
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.BadRequest, mismatchedParent.StatusCode);
        using var mismatchJson = JsonDocument.Parse(await mismatchedParent.Content.ReadAsStringAsync());
        Assert.Contains("same account type", mismatchJson.RootElement.GetProperty("message").GetString());

        var update = await client.PostAsync(
            $"/Accounts/ChartOfAccounts/Update/{createdId}",
            Form(new Dictionary<string, string>
            {
                ["Code"] = "1150",
                ["Name"] = "Petty Cash Fund",
                ["AccountType"] = "1",
                ["ParentAccountId"] = assetsId.ToString(),
                ["Description"] = "Updated cash float",
                ["IsActive"] = "false",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var listAfterUpdate = await GetAccountsAsync(client);
        var updated = listAfterUpdate.First(account => account.GetProperty("id").GetGuid() == createdId);
        Assert.Equal("Petty Cash Fund", updated.GetProperty("name").GetString());
        Assert.False(updated.GetProperty("isActive").GetBoolean());
        var assetsAfterCreate = listAfterUpdate.First(account => account.GetProperty("id").GetGuid() == assetsId);
        Assert.Equal(3, assetsAfterCreate.GetProperty("childCount").GetInt32());

        var blockedDelete = await client.PostAsync(
            $"/Accounts/ChartOfAccounts/Delete/{assetsId}",
            Form(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.BadRequest, blockedDelete.StatusCode);
        using var blockedJson = JsonDocument.Parse(await blockedDelete.Content.ReadAsStringAsync());
        Assert.Contains("child accounts", blockedJson.RootElement.GetProperty("message").GetString());

        var delete = await client.PostAsync(
            $"/Accounts/ChartOfAccounts/Delete/{createdId}",
            Form(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);

        var listAfterDelete = await GetAccountsAsync(client);
        Assert.DoesNotContain(listAfterDelete, account => account.GetProperty("id").GetGuid() == createdId);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/Accounts/ChartOfAccounts/Get/{createdId}")).StatusCode);

        using var globexClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var globexToken = await GetAntiforgeryTokenAsync(globexClient, "/Account/Login");
        await PostLoginAsync(globexClient, globexToken, "admin@globex.local", "Tenant@12345", tenantSlug: "globex");
        var globexList = await GetAccountsAsync(globexClient);
        Assert.DoesNotContain(globexList, account => account.GetProperty("id").GetGuid() == createdId);
        Assert.NotEmpty(globexList);
    }

    [Fact]
    public async Task Read_only_user_can_view_but_not_modify_chart_of_accounts()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        await PostLoginAsync(client, loginToken, "user@acme.local", "User@12345", tenantSlug: "acme");

        var pageResponse = await client.GetAsync("/Accounts/ChartOfAccounts");
        var pageHtml = await pageResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("id=\"ChartOfAccountsGrid\"", pageHtml);
        Assert.Contains("data-can-create=\"false\"", pageHtml);
        Assert.Contains("data-can-update=\"false\"", pageHtml);
        Assert.Contains("data-can-delete=\"false\"", pageHtml);

        var list = await GetAccountsAsync(client);
        Assert.Contains(list, account => account.GetProperty("code").GetString() == "1000");

        var token = await GetAntiforgeryTokenAsync(client, "/Accounts/ChartOfAccounts");
        var create = await client.PostAsync(
            "/Accounts/ChartOfAccounts/Create",
            Form(new Dictionary<string, string>
            {
                ["Code"] = "1999",
                ["Name"] = "Forbidden account",
                ["AccountType"] = "1",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);
        Assert.Contains("AccessDenied", create.Headers.Location?.OriginalString ?? string.Empty);

        var update = await client.PostAsync(
            $"/Accounts/ChartOfAccounts/Update/{Guid.NewGuid()}",
            Form(new Dictionary<string, string>
            {
                ["Code"] = "1999",
                ["Name"] = "Forbidden account",
                ["AccountType"] = "1",
                ["IsActive"] = "true",
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.Redirect, update.StatusCode);
        Assert.Contains("AccessDenied", update.Headers.Location?.OriginalString ?? string.Empty);

        var delete = await client.PostAsync(
            $"/Accounts/ChartOfAccounts/Delete/{Guid.NewGuid()}",
            Form(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.Redirect, delete.StatusCode);
        Assert.Contains("AccessDenied", delete.Headers.Location?.OriginalString ?? string.Empty);
    }

    private static FormUrlEncodedContent Form(Dictionary<string, string> values) => new(values);

    private static async Task<List<JsonElement>> GetAccountsAsync(HttpClient client)
    {
        using var document = JsonDocument.Parse(await client.GetStringAsync("/Accounts/ChartOfAccounts/List"));
        return document.RootElement.EnumerateArray().Select(element => element.Clone()).ToList();
    }

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var match = Regex.Match(
            html,
            "__RequestVerificationToken.*?value=\"([^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        Assert.True(match.Success, $"Antiforgery token was not rendered on {url}.");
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
