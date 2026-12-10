namespace MultiTenant.Infrastructure.Data;

/// <summary>
/// Deterministic fictional seed identifiers for local development and tests.
/// </summary>
public static class SeedIds
{
    public static readonly Guid TenantAId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid TenantBId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid InactiveTenantId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public static readonly Guid TenantAUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid TenantBUserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly Guid TenantAAdminId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    public static readonly Guid MultiTenantUserId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    public static readonly Guid InactiveTenantUserId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    public static readonly Guid PlatformAdminId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    public static readonly Guid TenantACustomer1Id = Guid.Parse("a1000001-0000-0000-0000-000000000001");
    public static readonly Guid TenantACustomer2Id = Guid.Parse("a1000001-0000-0000-0000-000000000002");
    public static readonly Guid TenantBCustomer1Id = Guid.Parse("b1000001-0000-0000-0000-000000000001");
    public static readonly Guid TenantBCustomer2Id = Guid.Parse("b1000001-0000-0000-0000-000000000002");

    public static readonly Guid TenantAOrder1Id = Guid.Parse("a2000001-0000-0000-0000-000000000001");
    public static readonly Guid TenantAOrder2Id = Guid.Parse("a2000001-0000-0000-0000-000000000002");
    public static readonly Guid TenantBOrder1Id = Guid.Parse("b2000001-0000-0000-0000-000000000001");
    public static readonly Guid TenantBOrder2Id = Guid.Parse("b2000001-0000-0000-0000-000000000002");
}
