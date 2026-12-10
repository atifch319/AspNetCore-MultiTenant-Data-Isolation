// EXCERPT — not independently runnable. Full implementation:
// src/MultiTenant.Infrastructure/Services/OrderService.cs (UpdateAsync)
//
// Secure update: load through tenant scope, verify ownership, apply DTO fields only, preserve TenantId.

using Microsoft.EntityFrameworkCore;
using MultiTenant.Application.Dtos;
using MultiTenant.Application.Validation;
using MultiTenant.Domain.Entities;
using MultiTenant.Domain.Interfaces;
using MultiTenant.Infrastructure.Data;

namespace QuickStart.After;

public static class SecureUpdateOrder
{
    public static async Task<Order?> ExecuteAsync(
        AppDbContext db,
        ITenantContext tenantContext,
        Guid id,
        UpdateOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (!tenantContext.IsResolved || tenantContext.TenantId is null)
        {
            throw new MissingTenantContextException();
        }

        var tenantId = tenantContext.TenantId.Value;

        // Global filter scopes the load. Do not Attach() a client-supplied detached entity.
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        if (order is null)
        {
            return null; // 404 — do not disclose cross-tenant existence
        }

        if (order.TenantId != tenantId)
        {
            throw new TenantOwnershipException("Cannot update an order owned by another tenant.");
        }

        order.TotalAmount = request.TotalAmount;
        order.OrderStatus = request.OrderStatus;
        // TenantId intentionally untouched

        await db.SaveChangesAsync(cancellationToken);
        return order;
    }
}
