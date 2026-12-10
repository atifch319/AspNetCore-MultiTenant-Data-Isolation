namespace MultiTenant.Application.Authorization;

public static class AuthPolicies
{
    public const string TenantMember = "TenantMember";
    public const string TenantAdministrator = "TenantAdministrator";
    public const string PlatformAdministrator = "PlatformAdministrator";
}

public static class AuthClaims
{
    public const string UserId = "sub";
    public const string UserName = "unique_name";
    public const string TenantId = "tenant_id";
    public const string TenantRole = "tenant_role";
    public const string IsPlatformAdmin = "is_platform_admin";
}
