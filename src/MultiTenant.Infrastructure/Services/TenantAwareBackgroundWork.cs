using MultiTenant.Application.Services;
using MultiTenant.Application.Validation;
using MultiTenant.Domain.Enums;
using MultiTenant.Domain.Interfaces;

namespace MultiTenant.Infrastructure.Services;

/// <summary>
/// Demonstrates that background work must set an explicit intended tenant context.
/// Hosted services do not inherit HTTP tenant middleware.
/// </summary>
public sealed class TenantAwareBackgroundWork
{
    private readonly ITenantContext _tenantContext;
    private readonly IOrderService _orders;

    public TenantAwareBackgroundWork(ITenantContext tenantContext, IOrderService orders)
    {
        _tenantContext = tenantContext;
        _orders = orders;
    }

    public async Task CancelPendingForTenantAsync(
        Guid tenantId,
        Guid actingUserId,
        TenantRole role,
        CancellationToken cancellationToken = default)
    {
        _tenantContext.Clear();
        _tenantContext.Set(tenantId, actingUserId, role);

        if (!_tenantContext.IsResolved)
        {
            throw new MissingTenantContextException("Background job missing trusted tenant context.");
        }

        await _orders.BulkCancelPendingAsync(cancellationToken);
    }
}
