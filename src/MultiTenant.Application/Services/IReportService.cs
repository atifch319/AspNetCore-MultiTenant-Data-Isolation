using MultiTenant.Application.Dtos;

namespace MultiTenant.Application.Services;

public interface IReportService
{
    Task<OrderSummaryDto> GetOrderSummaryAsync(CancellationToken cancellationToken = default);
}
