using MultiTenant.Domain.Entities;
using MultiTenant.Domain.Enums;

namespace MultiTenant.Infrastructure.Data;

public static class DemoSeedData
{
    private static readonly DateTime SeedUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static IReadOnlyList<Tenant> Tenants { get; } =
    [
        new() { Id = SeedIds.TenantAId, Name = "Northwind Demo", IsActive = true, CreatedAtUtc = SeedUtc },
        new() { Id = SeedIds.TenantBId, Name = "Contoso Demo", IsActive = true, CreatedAtUtc = SeedUtc },
        new() { Id = SeedIds.InactiveTenantId, Name = "Inactive Demo Co", IsActive = false, CreatedAtUtc = SeedUtc }
    ];

    public static IReadOnlyList<User> Users { get; } =
    [
        new() { Id = SeedIds.TenantAUserId, UserName = "TenantAUser", Email = "usera@northwind.demo", IsActive = true, CreatedAtUtc = SeedUtc },
        new() { Id = SeedIds.TenantBUserId, UserName = "TenantBUser", Email = "userb@contoso.demo", IsActive = true, CreatedAtUtc = SeedUtc },
        new() { Id = SeedIds.TenantAAdminId, UserName = "TenantAAdmin", Email = "admin@northwind.demo", IsActive = true, CreatedAtUtc = SeedUtc },
        new() { Id = SeedIds.MultiTenantUserId, UserName = "MultiTenantUser", Email = "multi@demo.local", IsActive = true, CreatedAtUtc = SeedUtc },
        new() { Id = SeedIds.InactiveTenantUserId, UserName = "InactiveTenantUser", Email = "inactive@demo.local", IsActive = true, CreatedAtUtc = SeedUtc },
        new() { Id = SeedIds.PlatformAdminId, UserName = "PlatformAdmin", Email = "platform@demo.local", IsActive = true, CreatedAtUtc = SeedUtc }
    ];

    public static IReadOnlyList<TenantMembership> Memberships { get; } =
    [
        new() { TenantId = SeedIds.TenantAId, UserId = SeedIds.TenantAUserId, Role = TenantRole.Member, IsActive = true },
        new() { TenantId = SeedIds.TenantBId, UserId = SeedIds.TenantBUserId, Role = TenantRole.Member, IsActive = true },
        new() { TenantId = SeedIds.TenantAId, UserId = SeedIds.TenantAAdminId, Role = TenantRole.Administrator, IsActive = true },
        new() { TenantId = SeedIds.TenantAId, UserId = SeedIds.MultiTenantUserId, Role = TenantRole.Member, IsActive = true },
        new() { TenantId = SeedIds.TenantBId, UserId = SeedIds.MultiTenantUserId, Role = TenantRole.Member, IsActive = true },
        new() { TenantId = SeedIds.InactiveTenantId, UserId = SeedIds.InactiveTenantUserId, Role = TenantRole.Member, IsActive = true },
        new() { TenantId = SeedIds.TenantAId, UserId = SeedIds.InactiveTenantUserId, Role = TenantRole.Member, IsActive = false }
    ];

    public static IReadOnlyList<Customer> Customers { get; } =
    [
        new() { Id = SeedIds.TenantACustomer1Id, TenantId = SeedIds.TenantAId, CustomerName = "Alfreds Futterkiste", Email = "alfreds@northwind.demo", CreatedAtUtc = SeedUtc },
        new() { Id = SeedIds.TenantACustomer2Id, TenantId = SeedIds.TenantAId, CustomerName = "Berglunds snabbkop", Email = "berglunds@northwind.demo", CreatedAtUtc = SeedUtc },
        new() { Id = SeedIds.TenantBCustomer1Id, TenantId = SeedIds.TenantBId, CustomerName = "Contoso Retail", Email = "retail@contoso.demo", CreatedAtUtc = SeedUtc },
        new() { Id = SeedIds.TenantBCustomer2Id, TenantId = SeedIds.TenantBId, CustomerName = "Contoso Wholesale", Email = "wholesale@contoso.demo", CreatedAtUtc = SeedUtc }
    ];

    public static IReadOnlyList<Order> Orders { get; } =
    [
        new()
        {
            Id = SeedIds.TenantAOrder1Id,
            TenantId = SeedIds.TenantAId,
            CustomerId = SeedIds.TenantACustomer1Id,
            OrderNumber = "ORD-1001",
            TotalAmount = 125.50m,
            OrderStatus = OrderStatus.Confirmed,
            CreatedAtUtc = SeedUtc.AddDays(1)
        },
        new()
        {
            Id = SeedIds.TenantAOrder2Id,
            TenantId = SeedIds.TenantAId,
            CustomerId = SeedIds.TenantACustomer2Id,
            OrderNumber = "ORD-1002",
            TotalAmount = 89.99m,
            OrderStatus = OrderStatus.Pending,
            CreatedAtUtc = SeedUtc.AddDays(2)
        },
        new()
        {
            Id = SeedIds.TenantBOrder1Id,
            TenantId = SeedIds.TenantBId,
            CustomerId = SeedIds.TenantBCustomer1Id,
            OrderNumber = "ORD-1001",
            TotalAmount = 999.00m,
            OrderStatus = OrderStatus.Shipped,
            CreatedAtUtc = SeedUtc.AddDays(1)
        },
        new()
        {
            Id = SeedIds.TenantBOrder2Id,
            TenantId = SeedIds.TenantBId,
            CustomerId = SeedIds.TenantBCustomer2Id,
            OrderNumber = "ORD-2001",
            TotalAmount = 450.25m,
            OrderStatus = OrderStatus.Pending,
            CreatedAtUtc = SeedUtc.AddDays(3)
        }
    ];
}
