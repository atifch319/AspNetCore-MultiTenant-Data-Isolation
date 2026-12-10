using MultiTenant.Application.Dtos;

namespace MultiTenant.Application.Services;

public interface ICustomerService
{
    Task<PagedResult<CustomerDto>> ListAsync(int page, int pageSize, string? search, CancellationToken cancellationToken = default);
    Task<CustomerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
