using Microsoft.EntityFrameworkCore;
using MultiTenant.Application.Dtos;
using MultiTenant.Application.Services;
using MultiTenant.Application.Validation;
using MultiTenant.Domain.Interfaces;
using MultiTenant.Infrastructure.Data;

namespace MultiTenant.Infrastructure.Services;

public sealed class CustomerService : ICustomerService
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public CustomerService(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    private void RequireTenant()
    {
        if (!_tenantContext.IsResolved)
        {
            throw new MissingTenantContextException();
        }
    }

    public async Task<PagedResult<CustomerDto>> ListAsync(int page, int pageSize, string? search, CancellationToken cancellationToken = default)
    {
        RequireTenant();
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Customers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(c => c.CustomerName.Contains(search) || c.Email.Contains(search));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(c => c.CustomerName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CustomerDto(c.Id, c.TenantId, c.CustomerName, c.Email, c.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<CustomerDto>(items, page, pageSize, total);
    }

    public async Task<CustomerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        RequireTenant();

        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        return customer is null
            ? null
            : new CustomerDto(customer.Id, customer.TenantId, customer.CustomerName, customer.Email, customer.CreatedAtUtc);
    }
}
