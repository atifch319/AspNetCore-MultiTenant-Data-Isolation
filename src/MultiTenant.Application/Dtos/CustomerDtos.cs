namespace MultiTenant.Application.Dtos;

public sealed record CustomerDto(
    Guid Id,
    Guid TenantId,
    string CustomerName,
    string Email,
    DateTime CreatedAtUtc);

public sealed record CreateCustomerRequest(
    string CustomerName,
    string Email);
