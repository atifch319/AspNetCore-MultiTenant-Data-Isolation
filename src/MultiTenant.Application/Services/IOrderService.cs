using MultiTenant.Application.Dtos;

namespace MultiTenant.Application.Services;

public interface IOrderService
{
    Task<PagedResult<OrderDto>> ListAsync(int page, int pageSize, string? search, CancellationToken cancellationToken = default);
    Task<OrderDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);
    Task<OrderDto?> UpdateAsync(Guid id, UpdateOrderRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<int> BulkCancelPendingAsync(CancellationToken cancellationToken = default);
}
