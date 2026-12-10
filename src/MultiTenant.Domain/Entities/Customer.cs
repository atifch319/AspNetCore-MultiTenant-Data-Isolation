namespace MultiTenant.Domain.Entities;

public sealed class Customer
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public required string CustomerName { get; set; }
    public required string Email { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public Tenant? Tenant { get; set; }
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
