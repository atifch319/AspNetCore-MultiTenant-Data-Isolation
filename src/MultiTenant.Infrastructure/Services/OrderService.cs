using Microsoft.EntityFrameworkCore;
using MultiTenant.Application.Dtos;
using MultiTenant.Application.Services;
using MultiTenant.Application.Validation;
using MultiTenant.Domain.Entities;
using MultiTenant.Domain.Enums;
using MultiTenant.Domain.Interfaces;
using MultiTenant.Infrastructure.Data;

namespace MultiTenant.Infrastructure.Services;

public sealed class OrderService : IOrderService
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public OrderService(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    private Guid RequireTenantId()
    {
        if (!_tenantContext.IsResolved || _tenantContext.TenantId is null)
        {
            throw new MissingTenantContextException();
        }

        return _tenantContext.TenantId.Value;
    }

    public async Task<PagedResult<OrderDto>> ListAsync(int page, int pageSize, string? search, CancellationToken cancellationToken = default)
    {
        RequireTenantId();
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        // Global query filter scopes to current tenant automatically.
        var query = _db.Orders.AsNoTracking().Include(o => o.Customer).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(o => o.OrderNumber.Contains(search) || (o.Customer != null && o.Customer.CustomerName.Contains(search)));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => Map(o))
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderDto>(items, page, pageSize, total);
    }

    public async Task<OrderDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        RequireTenantId();

        // Resource lookup is tenant-scoped via global filter. Missing records return null (404)
        // so we do not disclose existence of other tenants' resources.
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        return order is null ? null : Map(order);
    }

    public async Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        // Server assigns TenantId. Client-supplied tenant identity is ignored.
        // Related customer must belong to the same trusted tenant.
        var customer = await _db.Customers
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken)
            ?? throw new TenantOwnershipException("Customer was not found in the authorized tenant.");

        if (customer.TenantId != tenantId)
        {
            throw new TenantOwnershipException("Cannot create an order for a customer in another tenant.");
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customer.Id,
            OrderNumber = request.OrderNumber.Trim(),
            TotalAmount = request.TotalAmount,
            OrderStatus = request.OrderStatus,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(cancellationToken);

        return Map(order, customer.CustomerName);
    }

    public async Task<OrderDto?> UpdateAsync(Guid id, UpdateOrderRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        // Load through authorized tenant scope (global filter). Do not attach detached client entities.
        var order = await _db.Orders.Include(o => o.Customer).FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        if (order is null)
        {
            return null;
        }

        if (order.TenantId != tenantId)
        {
            throw new TenantOwnershipException("Cannot update an order owned by another tenant.");
        }

        // Apply only permitted DTO properties. Preserve TenantId.
        order.TotalAmount = request.TotalAmount;
        order.OrderStatus = request.OrderStatus;

        await _db.SaveChangesAsync(cancellationToken);
        return Map(order);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        if (order is null)
        {
            return false;
        }

        if (order.TenantId != tenantId)
        {
            throw new TenantOwnershipException("Cannot delete an order owned by another tenant.");
        }

        _db.Orders.Remove(order);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<int> BulkCancelPendingAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        // Explicit tenant predicate for ExecuteUpdate — global filters may not apply the same way.
        return await _db.Orders
            .Where(o => o.TenantId == tenantId && o.OrderStatus == OrderStatus.Pending)
            .ExecuteUpdateAsync(setters => setters.SetProperty(o => o.OrderStatus, OrderStatus.Cancelled), cancellationToken);
    }

    private static OrderDto Map(Order order, string? customerName = null) =>
        new(
            order.Id,
            order.TenantId,
            order.CustomerId,
            customerName ?? order.Customer?.CustomerName ?? string.Empty,
            order.OrderNumber,
            order.TotalAmount,
            order.OrderStatus,
            order.CreatedAtUtc);
}
