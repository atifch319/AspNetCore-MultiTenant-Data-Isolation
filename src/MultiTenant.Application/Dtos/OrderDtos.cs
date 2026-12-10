using MultiTenant.Domain.Enums;

namespace MultiTenant.Application.Dtos;

public sealed record OrderDto(
    Guid Id,
    Guid TenantId,
    Guid CustomerId,
    string CustomerName,
    string OrderNumber,
    decimal TotalAmount,
    OrderStatus OrderStatus,
    DateTime CreatedAtUtc);

public sealed record CreateOrderRequest(
    Guid CustomerId,
    string OrderNumber,
    decimal TotalAmount,
    OrderStatus OrderStatus = OrderStatus.Pending);

public sealed record UpdateOrderRequest(
    decimal TotalAmount,
    OrderStatus OrderStatus);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);
