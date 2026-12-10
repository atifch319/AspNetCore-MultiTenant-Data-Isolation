using MultiTenant.Domain.Enums;
using MultiTenant.Domain.Interfaces;

namespace MultiTenant.Application.Tenancy;

public sealed class TenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }
    public Guid? UserId { get; private set; }
    public TenantRole? Role { get; private set; }
    public bool IsResolved => TenantId.HasValue && UserId.HasValue;
    public bool IsPlatformAdministrator { get; private set; }

    public void Set(Guid tenantId, Guid userId, TenantRole role, bool isPlatformAdministrator = false)
    {
        TenantId = tenantId;
        UserId = userId;
        Role = role;
        IsPlatformAdministrator = isPlatformAdministrator;
    }

    public void Clear()
    {
        TenantId = null;
        UserId = null;
        Role = null;
        IsPlatformAdministrator = false;
    }
}
