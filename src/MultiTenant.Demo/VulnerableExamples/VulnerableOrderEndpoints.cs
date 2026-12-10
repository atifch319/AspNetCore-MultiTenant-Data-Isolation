using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MultiTenant.Domain.Entities;
using MultiTenant.Infrastructure.Data;

namespace MultiTenant.Demo.VulnerableExamples;

/// <summary>
/// INTENTIONALLY VULNERABLE — Development-only demonstration.
/// Shows why authentication alone does not isolate tenant data.
/// NEVER deploy publicly. Disabled by default. Refuses Production startup.
/// </summary>
public static class VulnerableOrderEndpoints
{
    public static IEndpointRouteBuilder MapVulnerableDemoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/vulnerable")
            .WithTags("VULNERABLE DEMO — Development Only")
            .RequireAuthorization();

        group.MapGet("/orders", ListAllOrdersWithoutTenantScope)
            .WithName("VulnerableListOrders")
            .WithSummary("BEFORE: Authenticated list with NO tenant scope — leaks all tenants' orders.");

        group.MapGet("/orders/{id:guid}", GetOrderWithoutOwnershipCheck)
            .WithName("VulnerableGetOrder")
            .WithSummary("BEFORE: Record lookup without tenant ownership validation.");

        group.MapPut("/orders/{id:guid}", UpdateOrderWithoutOwnershipCheck)
            .WithName("VulnerableUpdateOrder")
            .WithSummary("BEFORE: Write path without tenant ownership validation.");

        return endpoints;
    }

    public static void EnsureVulnerableDemoIsSafe(IHostEnvironment environment, IOptions<VulnerableDemoOptions> options, ILogger logger)
    {
        if (environment.IsProduction() && options.Value.Enabled)
        {
            throw new InvalidOperationException(
                "Vulnerable demo endpoints are enabled in Production. Refusing to start. " +
                "Set VulnerableDemo:Enabled=false or remove the opt-in.");
        }

        if (options.Value.Enabled)
        {
            logger.LogWarning(
                "SECURITY WARNING: Vulnerable multi-tenant demo endpoints are ENABLED. " +
                "Use only on loopback/local Development with fictional seed data. Never deploy publicly.");
        }
    }

    /// <summary>
    /// BEFORE: Any authenticated user receives every order in the shared table.
    /// Authentication answers "who are you?" — not "which tenant's data may you see?"
    /// </summary>
    private static async Task<IResult> ListAllOrdersWithoutTenantScope(
        AppDbContext db,
        IOptions<VulnerableDemoOptions> options,
        CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled)
        {
            return Results.NotFound();
        }

        // IgnoreQueryFilters + no TenantId predicate = cross-tenant exposure.
        var orders = await db.Orders
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Select(o => new
            {
                o.Id,
                o.TenantId,
                o.CustomerId,
                o.OrderNumber,
                o.TotalAmount,
                o.OrderStatus,
                o.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return Results.Ok(orders);
    }

    private static async Task<IResult> GetOrderWithoutOwnershipCheck(
        Guid id,
        AppDbContext db,
        IOptions<VulnerableDemoOptions> options,
        CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled)
        {
            return Results.NotFound();
        }

        var order = await db.Orders.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        return order is null ? Results.NotFound() : Results.Ok(order);
    }

    private static async Task<IResult> UpdateOrderWithoutOwnershipCheck(
        Guid id,
        VulnerableUpdateOrderRequest request,
        AppDbContext db,
        IOptions<VulnerableDemoOptions> options,
        CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled)
        {
            return Results.NotFound();
        }

        // Intentionally uses ExecuteUpdate to bypass SaveChanges ownership interceptors,
        // demonstrating a write path that ignores tenant ownership validation.
        var affected = await db.Orders
            .IgnoreQueryFilters()
            .Where(o => o.Id == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(o => o.TotalAmount, request.TotalAmount)
                    .SetProperty(o => o.OrderStatus, request.OrderStatus),
                cancellationToken);

        if (affected == 0)
        {
            return Results.NotFound();
        }

        var order = await db.Orders.IgnoreQueryFilters().AsNoTracking().FirstAsync(o => o.Id == id, cancellationToken);
        return Results.Ok(order);
    }
}

public sealed record VulnerableUpdateOrderRequest(decimal TotalAmount, MultiTenant.Domain.Enums.OrderStatus OrderStatus);

public static class VulnerableDemoServiceCollectionExtensions
{
    public static IServiceCollection AddVulnerableDemo(this IServiceCollection services, Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        services.Configure<VulnerableDemoOptions>(configuration.GetSection(VulnerableDemoOptions.SectionName));
        return services;
    }
}
