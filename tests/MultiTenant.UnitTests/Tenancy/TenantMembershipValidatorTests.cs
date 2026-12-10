using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MultiTenant.Application.Tenancy;
using MultiTenant.Domain.Enums;
using MultiTenant.Infrastructure.Data;
using MultiTenant.Infrastructure.Tenancy;

namespace MultiTenant.UnitTests.Tenancy;

public sealed class TenantMembershipValidatorTests
{
    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options, new TenantContext());
        db.Tenants.AddRange(DemoSeedData.Tenants);
        db.Users.AddRange(DemoSeedData.Users);
        db.TenantMemberships.AddRange(DemoSeedData.Memberships);
        db.SaveChanges();
        return db;
    }

    [Fact]
    public async Task Valid_membership_succeeds()
    {
        await using var db = CreateDb();
        var validator = new TenantMembershipValidator(db);

        var result = await validator.ValidateAsync(SeedIds.TenantAUserId, SeedIds.TenantAId);

        result.IsValid.Should().BeTrue();
        result.Role.Should().Be(TenantRole.Member);
    }

    [Fact]
    public async Task Invalid_membership_rejected()
    {
        await using var db = CreateDb();
        var validator = new TenantMembershipValidator(db);

        var result = await validator.ValidateAsync(SeedIds.TenantAUserId, SeedIds.TenantBId);

        result.IsValid.Should().BeFalse();
        result.FailureReason.Should().Contain("not a member");
    }

    [Fact]
    public async Task Inactive_tenant_rejected()
    {
        await using var db = CreateDb();
        var validator = new TenantMembershipValidator(db);

        var result = await validator.ValidateAsync(SeedIds.InactiveTenantUserId, SeedIds.InactiveTenantId);

        result.IsValid.Should().BeFalse();
        result.FailureReason.Should().Contain("inactive");
    }

    [Fact]
    public async Task Inactive_membership_rejected()
    {
        await using var db = CreateDb();
        var validator = new TenantMembershipValidator(db);

        var result = await validator.ValidateAsync(SeedIds.InactiveTenantUserId, SeedIds.TenantAId);

        result.IsValid.Should().BeFalse();
        result.FailureReason.Should().Contain("inactive");
    }

    [Fact]
    public async Task Multiple_authorized_memberships_listed()
    {
        await using var db = CreateDb();
        var validator = new TenantMembershipValidator(db);

        var memberships = await validator.GetActiveMembershipsAsync(SeedIds.MultiTenantUserId);

        memberships.Count(m => m.MembershipIsActive && m.TenantIsActive).Should().Be(2);
    }
}
