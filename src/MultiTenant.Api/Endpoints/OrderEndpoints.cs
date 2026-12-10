using Microsoft.AspNetCore.Mvc;
using MultiTenant.Application.Authorization;
using MultiTenant.Application.Dtos;
using MultiTenant.Application.Services;
using MultiTenant.Application.Validation;

namespace MultiTenant.Api.Endpoints;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/orders")
            .WithTags("Orders")
            .RequireAuthorization(AuthPolicies.TenantMember);

        group.MapGet("/", ListOrders);
        group.MapGet("/{id:guid}", GetOrder);
        group.MapPost("/", CreateOrder);
        group.MapPut("/{id:guid}", UpdateOrder);
        group.MapDelete("/{id:guid}", DeleteOrder);
        group.MapPost("/bulk-cancel-pending", BulkCancelPending)
            .RequireAuthorization(AuthPolicies.TenantAdministrator);

        return endpoints;
    }

    private static async Task<IResult> ListOrders(
        IOrderService orders,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null)
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : pageSize;
        var result = await orders.ListAsync(page, pageSize, search, cancellationToken);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetOrder(Guid id, IOrderService orders, CancellationToken cancellationToken)
    {
        // 404 for missing-or-unauthorized to avoid cross-tenant existence disclosure.
        var order = await orders.GetByIdAsync(id, cancellationToken);
        return order is null ? Results.NotFound() : Results.Ok(order);
    }

    private static async Task<IResult> CreateOrder(
        CreateOrderRequest request,
        IOrderService orders,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await orders.CreateAsync(request, cancellationToken);
            return Results.Created($"/api/orders/{created.Id}", created);
        }
        catch (TenantOwnershipException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> UpdateOrder(
        Guid id,
        UpdateOrderRequest request,
        IOrderService orders,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await orders.UpdateAsync(id, request, cancellationToken);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        }
        catch (TenantOwnershipException)
        {
            return Results.NotFound();
        }
    }

    private static async Task<IResult> DeleteOrder(Guid id, IOrderService orders, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await orders.DeleteAsync(id, cancellationToken);
            return deleted ? Results.NoContent() : Results.NotFound();
        }
        catch (TenantOwnershipException)
        {
            return Results.NotFound();
        }
    }

    private static async Task<IResult> BulkCancelPending(IOrderService orders, CancellationToken cancellationToken)
    {
        var affected = await orders.BulkCancelPendingAsync(cancellationToken);
        return Results.Ok(new { affected });
    }
}
