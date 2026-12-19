namespace MultiTERP.Shared.Constants;

public static class AppClaimTypes
{
    public const string TenantId = "tenant_id";
    public const string TenantSlug = "tenant_slug";
    public const string TenantName = "tenant_name";
    public const string IsHost = "is_host";
    public const string DisplayName = "display_name";
    public const string ProfileImagePath = "profile_image_path";
}

public static class AppPolicies
{
    /// <summary>Only users that belong to the host (platform) tenant may pass.</summary>
    public const string HostOnly = "HostOnly";
}

public static class SystemRoleNames
{
    public const string HostAdmin = "Host Admin";
    public const string TenantAdmin = "Tenant Admin";
    public const string TenantUser = "Tenant User";
}

public static class AppHeaders
{
    /// <summary>Optional tenant hint for anonymous requests / APIs (slug).</summary>
    public const string Tenant = "X-Tenant";
}
