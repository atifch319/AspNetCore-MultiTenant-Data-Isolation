// EXCERPT — not independently runnable. Full implementation:
// src/MultiTenant.Infrastructure/Services/OrderService.cs (CreateAsync)
//
// Secure create: server assigns TenantId; related customer must belong to the same tenant.

using Microsoft.EntityFrameworkCore;
using MultiTenant.Application.Dtos;
using MultiTenant.Application.Validation;
using MultiTenant.Domain.Entities;
using MultiTenant.Domain.Interfaces;
using MultiTenant.Infrastructure.Data;

namespace QuickStart.After;

public static class SecureCreateOrder
{
    public static async Task<Order> ExecuteAsync(
        AppDbContext db,
        ITenantContext tenantContext,
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (!tenantContext.IsResolved || tenantContext.TenantId is null)
        {
            throw new MissingTenantContextException();
        }

        var tenantId = tenantContext.TenantId.Value;

        var customer = await db.Customers
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken)
            ?? throw new TenantOwnershipException("Customer was not found in the authorized tenant.");

        // Client cannot assign another tenant's customer (filter + explicit check).
        if (customer.TenantId != tenantId)
        {
            throw new TenantOwnershipException("Cannot create an order for a customer in another tenant.");
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId, // server-assigned — never bind TenantId from the client DTO
            CustomerId = customer.Id,
            OrderNumber = request.OrderNumber.Trim(),
            TotalAmount = request.TotalAmount,
            OrderStatus = request.OrderStatus,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        return order;
    }
}
