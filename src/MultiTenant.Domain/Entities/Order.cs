using MultiTenant.Domain.Enums;

namespace MultiTenant.Domain.Entities;

public sealed class Order
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public required string OrderNumber { get; set; }
    public decimal TotalAmount { get; set; }
    public OrderStatus OrderStatus { get; set; } = OrderStatus.Pending;
    public DateTime CreatedAtUtc { get; set; }

    public Tenant? Tenant { get; set; }
    public Customer? Customer { get; set; }
}
