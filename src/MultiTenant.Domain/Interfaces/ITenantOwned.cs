namespace MultiTenant.Domain.Interfaces;

/// <summary>
/// Marker for entities that belong to a single tenant and must be filtered by TenantId.
/// </summary>
public interface ITenantOwned
{
    Guid TenantId { get; set; }
}
