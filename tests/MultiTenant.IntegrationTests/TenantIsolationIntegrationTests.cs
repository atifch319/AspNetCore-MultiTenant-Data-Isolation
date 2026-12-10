using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MultiTenant.Application.Dtos;
using MultiTenant.Domain.Enums;
using MultiTenant.Infrastructure.Data;
using MultiTenant.IntegrationTests.Fixtures;

namespace MultiTenant.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class TenantIsolationIntegrationTests
{
    private readonly SqlServerFixture _fixture;

    public TenantIsolationIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    private MultiTenantWebApplicationFactory CreateFactory(bool vulnerable = false) =>
        new(_fixture.ConnectionString, vulnerable);

    [Fact]
    public async Task Unauthenticated_requests_rejected()
    {
        await using var factory = CreateFactory();
        var client = factory.CreateClient();
        var response = await client.GetAsync("/api/orders");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Tenant_A_lists_only_its_orders()
    {
        await using var factory = CreateFactory();
        var client = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantAUser", SeedIds.TenantAId);
        var result = await client.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders?page=1&pageSize=50");
        result.Should().NotBeNull();
        result!.Items.Should().OnlyContain(o => o.TenantId == SeedIds.TenantAId);
        result.Items.Should().Contain(o => o.OrderNumber == "ORD-1001" && o.TotalAmount == 125.50m);
        result.Items.Should().NotContain(o => o.Id == SeedIds.TenantBOrder1Id);
    }

    [Fact]
    public async Task Tenant_B_lists_only_its_orders()
    {
        await using var factory = CreateFactory();
        var client = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantBUser", SeedIds.TenantBId);
        var result = await client.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders?page=1&pageSize=50");
        result!.Items.Should().OnlyContain(o => o.TenantId == SeedIds.TenantBId);
        result.Items.Should().Contain(o => o.OrderNumber == "ORD-1001" && o.TotalAmount == 999.00m);
    }

    [Fact]
    public async Task Tenant_A_cannot_read_Tenant_B_records()
    {
        await using var factory = CreateFactory();
        var client = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantAUser", SeedIds.TenantAId);
        var response = await client.GetAsync($"/api/orders/{SeedIds.TenantBOrder1Id}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Tenant_A_cannot_update_Tenant_B_records()
    {
        await using var factory = CreateFactory();
        var client = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantAUser", SeedIds.TenantAId);
        var response = await client.PutAsJsonAsync(
            $"/api/orders/{SeedIds.TenantBOrder1Id}",
            new UpdateOrderRequest(1m, OrderStatus.Cancelled));
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Tenant_A_cannot_delete_Tenant_B_records()
    {
        await using var factory = CreateFactory();
        var client = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantAUser", SeedIds.TenantAId);
        var response = await client.DeleteAsync($"/api/orders/{SeedIds.TenantBOrder1Id}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Unauthorized_tenant_selection_rejected()
    {
        await using var factory = CreateFactory();
        var client = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantAUser", SeedIds.TenantAId);
        client.DefaultRequestHeaders.Remove("X-Tenant-Id");
        client.DefaultRequestHeaders.Add("X-Tenant-Id", SeedIds.TenantBId.ToString());
        var response = await client.GetAsync("/api/orders");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task New_records_receive_server_assigned_tenant_id()
    {
        await using var factory = CreateFactory();
        var client = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantAUser", SeedIds.TenantAId);
        var response = await client.PostAsJsonAsync("/api/orders", new CreateOrderRequest(
            SeedIds.TenantACustomer1Id,
            $"ORD-{Guid.NewGuid():N}".Substring(0, 12),
            42m));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<OrderDto>();
        created!.TenantId.Should().Be(SeedIds.TenantAId);
    }

    [Fact]
    public async Task Reports_and_aggregates_are_tenant_scoped()
    {
        await using var factory = CreateFactory();
        var clientA = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantAUser", SeedIds.TenantAId);
        var summaryA = await clientA.GetFromJsonAsync<OrderSummaryDto>("/api/reports/order-summary");
        summaryA!.TenantId.Should().Be(SeedIds.TenantAId);
        summaryA.OrderCount.Should().BeGreaterThan(0);

        var clientB = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantBUser", SeedIds.TenantBId);
        var summaryB = await clientB.GetFromJsonAsync<OrderSummaryDto>("/api/reports/order-summary");
        summaryB!.TenantId.Should().Be(SeedIds.TenantBId);
        summaryA.TotalRevenue.Should().NotBe(summaryB.TotalRevenue);
    }

    [Fact]
    public async Task Pagination_is_tenant_scoped()
    {
        await using var factory = CreateFactory();
        var client = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantAUser", SeedIds.TenantAId);
        var page = await client.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders?page=1&pageSize=1");
        // TotalCount may grow when other tests insert Tenant A orders into the shared container DB.
        // Isolation proof: page contents and totals must never include another tenant.
        page!.PageSize.Should().Be(1);
        page.Items.Should().HaveCount(1);
        page.Items.Should().OnlyContain(o => o.TenantId == SeedIds.TenantAId);
        page.TotalCount.Should().BeGreaterThanOrEqualTo(2);
        page.Items.Should().NotContain(o => o.TenantId == SeedIds.TenantBId);
    }

    [Fact]
    public async Task Consecutive_requests_from_different_tenants_remain_isolated()
    {
        await using var factory = CreateFactory();
        var clientA = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantAUser", SeedIds.TenantAId);
        var clientB = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantBUser", SeedIds.TenantBId);

        var a1 = await clientA.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders");
        var b1 = await clientB.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders");
        var a2 = await clientA.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders");

        a1!.Items.Should().OnlyContain(o => o.TenantId == SeedIds.TenantAId);
        b1!.Items.Should().OnlyContain(o => o.TenantId == SeedIds.TenantBId);
        a2!.Items.Should().OnlyContain(o => o.TenantId == SeedIds.TenantAId);
    }

    [Fact]
    public async Task Concurrent_requests_from_different_tenants_remain_isolated()
    {
        await using var factory = CreateFactory();
        var clientA = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantAUser", SeedIds.TenantAId);
        var clientB = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantBUser", SeedIds.TenantBId);

        var taskA = clientA.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders");
        var taskB = clientB.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders");
        await Task.WhenAll(taskA, taskB);

        taskA.Result!.Items.Should().OnlyContain(o => o.TenantId == SeedIds.TenantAId);
        taskB.Result!.Items.Should().OnlyContain(o => o.TenantId == SeedIds.TenantBId);
    }

    [Fact]
    public async Task Bulk_cancel_is_tenant_scoped()
    {
        await using var factory = CreateFactory();
        var adminA = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantAAdmin", SeedIds.TenantAId);
        var userB = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantBUser", SeedIds.TenantBId);

        var beforeB = await userB.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders?page=1&pageSize=50");
        var pendingBBefore = beforeB!.Items.Count(o => o.OrderStatus == OrderStatus.Pending);

        var response = await adminA.PostAsync("/api/orders/bulk-cancel-pending", null);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var afterB = await userB.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders?page=1&pageSize=50");
        afterB!.Items.Count(o => o.OrderStatus == OrderStatus.Pending).Should().Be(pendingBBefore);
        afterB.Items.Should().OnlyContain(o => o.TenantId == SeedIds.TenantBId);
    }

    [Fact]
    public async Task Cross_tenant_foreign_keys_rejected_by_sql_server()
    {
        await using var factory = CreateFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MultiTenant.Infrastructure.Data.AppDbContext>();
        var tenantContext = scope.ServiceProvider.GetRequiredService<MultiTenant.Domain.Interfaces.ITenantContext>();
        tenantContext.Set(SeedIds.TenantAId, SeedIds.TenantAUserId, TenantRole.Member);

        db.Orders.Add(new MultiTenant.Domain.Entities.Order
        {
            Id = Guid.NewGuid(),
            TenantId = SeedIds.TenantAId,
            CustomerId = SeedIds.TenantBCustomer1Id,
            OrderNumber = "ORD-CROSS",
            TotalAmount = 1m,
            OrderStatus = OrderStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        });

        var act = async () => await db.SaveChangesAsync();
        // Must be a database update failure (composite FK), not a connectivity failure.
        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Vulnerable_endpoints_unavailable_when_disabled()
    {
        await using var factory = CreateFactory(vulnerable: false);
        var client = await TestAuthHelper.CreateAuthenticatedClientAsync(factory, "TenantAUser", SeedIds.TenantAId);
        var response = await client.GetAsync("/api/vulnerable/orders");
        response.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task Vulnerable_endpoints_refuse_production_startup()
    {
        var environment = new FakeHostEnvironment
        {
            EnvironmentName = Microsoft.Extensions.Hosting.Environments.Production
        };
        var options = Microsoft.Extensions.Options.Options.Create(
            new MultiTenant.Demo.VulnerableExamples.VulnerableDemoOptions { Enabled = true });
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        var act = () => MultiTenant.Demo.VulnerableExamples.VulnerableOrderEndpoints.EnsureVulnerableDemoIsSafe(
            environment, options, logger);

        act.Should().Throw<InvalidOperationException>().WithMessage("*Production*");
        await Task.CompletedTask;
    }
}

file sealed class FakeHostEnvironment : Microsoft.Extensions.Hosting.IHostEnvironment
{
    public string EnvironmentName { get; set; } = Microsoft.Extensions.Hosting.Environments.Production;
    public string ApplicationName { get; set; } = "MultiTenant.Api";
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } =
        new Microsoft.Extensions.FileProviders.NullFileProvider();
}
