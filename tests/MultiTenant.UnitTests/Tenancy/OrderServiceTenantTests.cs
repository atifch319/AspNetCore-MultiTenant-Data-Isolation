using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MultiTenant.Application.Dtos;
using MultiTenant.Application.Tenancy;
using MultiTenant.Application.Validation;
using MultiTenant.Domain.Enums;
using MultiTenant.Infrastructure.Data;
using MultiTenant.Infrastructure.Services;

namespace MultiTenant.UnitTests.Tenancy;

public sealed class OrderServiceTenantTests
{
    private static (AppDbContext Db, TenantContext Context, OrderService Service) Create()
    {
        var tenantContext = new TenantContext();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options, tenantContext);
        db.Tenants.AddRange(DemoSeedData.Tenants);
        db.Users.AddRange(DemoSeedData.Users);
        db.TenantMemberships.AddRange(DemoSeedData.Memberships);
        db.Customers.AddRange(DemoSeedData.Customers);
        db.Orders.AddRange(DemoSeedData.Orders);
        db.SaveChanges();
        return (db, tenantContext, new OrderService(db, tenantContext));
    }

    [Fact]
    public async Task Missing_tenant_context_fails_closed()
    {
        var (db, _, service) = Create();
        await using (db)
        {
            var act = async () => await service.ListAsync(1, 10, null);
            await act.Should().ThrowAsync<MissingTenantContextException>();
        }
    }

    [Fact]
    public async Task Server_assigns_tenant_id_on_create()
    {
        var (db, context, service) = Create();
        await using (db)
        {
            context.Set(SeedIds.TenantAId, SeedIds.TenantAUserId, TenantRole.Member);
            var created = await service.CreateAsync(new CreateOrderRequest(
                SeedIds.TenantACustomer1Id,
                "ORD-9001",
                10m));

            created.TenantId.Should().Be(SeedIds.TenantAId);
        }
    }

    [Fact]
    public async Task Cross_tenant_customer_relationship_rejected()
    {
        var (db, context, service) = Create();
        await using (db)
        {
            context.Set(SeedIds.TenantAId, SeedIds.TenantAUserId, TenantRole.Member);
            var act = async () => await service.CreateAsync(new CreateOrderRequest(
                SeedIds.TenantBCustomer1Id,
                "ORD-9002",
                10m));

            await act.Should().ThrowAsync<TenantOwnershipException>();
        }
    }

    [Fact]
    public async Task Update_preserves_tenant_id_and_applies_dto_only()
    {
        var (db, context, service) = Create();
        await using (db)
        {
            context.Set(SeedIds.TenantAId, SeedIds.TenantAUserId, TenantRole.Member);
            var updated = await service.UpdateAsync(
                SeedIds.TenantAOrder1Id,
                new UpdateOrderRequest(55m, OrderStatus.Shipped));

            updated.Should().NotBeNull();
            updated!.TenantId.Should().Be(SeedIds.TenantAId);
            updated.TotalAmount.Should().Be(55m);
            updated.OrderStatus.Should().Be(OrderStatus.Shipped);
        }
    }

    [Fact]
    public async Task Tenant_admin_role_is_distinct_from_member()
    {
        var context = new TenantContext();
        context.Set(SeedIds.TenantAId, SeedIds.TenantAAdminId, TenantRole.Administrator);
        context.Role.Should().Be(TenantRole.Administrator);
        context.IsPlatformAdministrator.Should().BeFalse();
    }

    [Fact]
    public void Platform_administrator_flag_is_explicit()
    {
        var context = new TenantContext();
        context.Set(Guid.Empty, SeedIds.PlatformAdminId, TenantRole.Administrator, isPlatformAdministrator: true);
        context.IsPlatformAdministrator.Should().BeTrue();
    }
}
