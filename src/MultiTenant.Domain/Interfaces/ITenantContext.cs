using MultiTenant.Domain.Enums;

namespace MultiTenant.Domain.Interfaces;

/// <summary>
/// Trusted, request-scoped tenant context established only after authentication
/// and active membership validation. Never populate from client input alone.
/// </summary>
public interface ITenantContext
{
    Guid? TenantId { get; }
    Guid? UserId { get; }
    TenantRole? Role { get; }
    bool IsResolved { get; }
    bool IsPlatformAdministrator { get; }

    void Set(Guid tenantId, Guid userId, TenantRole role, bool isPlatformAdministrator = false);
    void Clear();
}
