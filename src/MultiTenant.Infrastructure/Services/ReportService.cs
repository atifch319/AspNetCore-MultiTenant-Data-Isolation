using Microsoft.EntityFrameworkCore;
using MultiTenant.Application.Dtos;
using MultiTenant.Application.Services;
using MultiTenant.Application.Validation;
using MultiTenant.Domain.Interfaces;
using MultiTenant.Infrastructure.Data;

namespace MultiTenant.Infrastructure.Services;

public sealed class ReportService : IReportService
{
    private readonly AppDbContext _db;
    private readonly ITenantContext _tenantContext;

    public ReportService(AppDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<OrderSummaryDto> GetOrderSummaryAsync(CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.IsResolved || _tenantContext.TenantId is null)
        {
            throw new MissingTenantContextException();
        }

        var tenantId = _tenantContext.TenantId.Value;

        // Aggregates must remain tenant-scoped — filters apply to Count/Sum queries.
        var orders = _db.Orders.AsNoTracking();
        var count = await orders.CountAsync(cancellationToken);
        var total = count == 0 ? 0m : await orders.SumAsync(o => o.TotalAmount, cancellationToken);
        var average = count == 0 ? 0m : total / count;

        return new OrderSummaryDto(tenantId, count, total, average);
    }
}
