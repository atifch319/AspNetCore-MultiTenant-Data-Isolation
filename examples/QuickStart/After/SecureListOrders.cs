// EXCERPT — not independently runnable. Full implementation:
// src/MultiTenant.Infrastructure/Services/OrderService.cs
// src/MultiTenant.Api/Middleware/TenantContextMiddleware.cs
//
// AFTER: Trusted tenant context is established only after membership validation.
// EF Core global query filters automatically scope reads to CurrentTenantId.

using Microsoft.EntityFrameworkCore;
using MultiTenant.Application.Validation;
using MultiTenant.Domain.Interfaces;
using MultiTenant.Infrastructure.Data;

namespace QuickStart.After;

public static class SecureListOrders
{
    public static async Task<object> ExecuteAsync(
        AppDbContext db,
        ITenantContext tenantContext,
        CancellationToken cancellationToken)
    {
        if (!tenantContext.IsResolved)
        {
            throw new MissingTenantContextException();
        }

        // Global HasQueryFilter on Orders adds: TenantId == CurrentTenantId
        var orders = await db.Orders
            .AsNoTracking()
            .Select(o => new
            {
                o.Id,
                o.TenantId,
                o.OrderNumber,
                o.TotalAmount
            })
            .ToListAsync(cancellationToken);

        return orders;
    }
}
