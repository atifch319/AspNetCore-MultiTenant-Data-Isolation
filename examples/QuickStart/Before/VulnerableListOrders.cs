// EXCERPT — not independently runnable. Full implementation:
// src/MultiTenant.Demo/VulnerableExamples/VulnerableOrderEndpoints.cs
//
// BEFORE: Authentication alone. Any authenticated caller can list EVERY tenant's orders
// because the query ignores tenant filters and has no TenantId predicate.

using Microsoft.EntityFrameworkCore;
using MultiTenant.Infrastructure.Data;

namespace QuickStart.Before;

public static class VulnerableListOrders
{
    public static async Task<object> ExecuteAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        // DANGEROUS: IgnoreQueryFilters + no tenant predicate = cross-tenant exposure.
        var orders = await db.Orders
            .IgnoreQueryFilters()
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
