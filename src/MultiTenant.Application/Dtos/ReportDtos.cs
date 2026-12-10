namespace MultiTenant.Application.Dtos;

public sealed record OrderSummaryDto(
    Guid TenantId,
    int OrderCount,
    decimal TotalRevenue,
    decimal AverageOrderValue);
