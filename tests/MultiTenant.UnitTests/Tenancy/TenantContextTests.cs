using FluentAssertions;
using MultiTenant.Application.Tenancy;
using MultiTenant.Domain.Enums;

namespace MultiTenant.UnitTests.Tenancy;

public sealed class TenantContextTests
{
    [Fact]
    public void Missing_tenant_context_is_not_resolved()
    {
        var context = new TenantContext();
        context.IsResolved.Should().BeFalse();
        context.TenantId.Should().BeNull();
    }

    [Fact]
    public void Set_establishes_trusted_context()
    {
        var context = new TenantContext();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        context.Set(tenantId, userId, TenantRole.Member);

        context.IsResolved.Should().BeTrue();
        context.TenantId.Should().Be(tenantId);
        context.UserId.Should().Be(userId);
        context.Role.Should().Be(TenantRole.Member);
    }

    [Fact]
    public void Clear_resets_context_fail_closed()
    {
        var context = new TenantContext();
        context.Set(Guid.NewGuid(), Guid.NewGuid(), TenantRole.Administrator);
        context.Clear();
        context.IsResolved.Should().BeFalse();
    }
}
