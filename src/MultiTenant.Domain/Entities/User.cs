namespace MultiTenant.Domain.Entities;

public sealed class User
{
    public Guid Id { get; set; }
    public required string UserName { get; set; }
    public required string Email { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }

    public ICollection<TenantMembership> Memberships { get; set; } = new List<TenantMembership>();
}
