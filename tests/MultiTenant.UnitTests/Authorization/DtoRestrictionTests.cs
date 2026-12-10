using FluentAssertions;
using MultiTenant.Application.Dtos;
using MultiTenant.Domain.Enums;

namespace MultiTenant.UnitTests.Authorization;

public sealed class DtoRestrictionTests
{
    [Fact]
    public void Create_order_request_does_not_accept_tenant_id()
    {
        var properties = typeof(CreateOrderRequest).GetProperties().Select(p => p.Name).ToArray();
        properties.Should().NotContain("TenantId");
        properties.Should().Contain(new[] { "CustomerId", "OrderNumber", "TotalAmount", "OrderStatus" });
    }

    [Fact]
    public void Update_order_request_does_not_accept_tenant_or_customer_reassignment()
    {
        var properties = typeof(UpdateOrderRequest).GetProperties().Select(p => p.Name).ToArray();
        properties.Should().BeEquivalentTo(new[] { "TotalAmount", "OrderStatus" });
    }

    [Fact]
    public void Unauthorized_tenant_reassignment_is_not_part_of_update_contract()
    {
        var request = new UpdateOrderRequest(1m, OrderStatus.Cancelled);
        request.GetType().GetProperty("TenantId").Should().BeNull();
    }
}
