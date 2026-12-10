using MultiTenant.Domain.Enums;

namespace MultiTenant.Domain.Entities;

public sealed class TenantMembership
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public TenantRole Role { get; set; } = TenantRole.Member;
    public bool IsActive { get; set; } = true;

    public Tenant? Tenant { get; set; }
    public User? User { get; set; }
}
