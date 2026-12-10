using Microsoft.AspNetCore.Mvc;
using MultiTenant.Application.Authorization;
using MultiTenant.Application.Services;

namespace MultiTenant.Api.Endpoints;

public static class CustomerEndpoints
{
    public static IEndpointRouteBuilder MapCustomerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customers")
            .WithTags("Customers")
            .RequireAuthorization(AuthPolicies.TenantMember);

        group.MapGet("/", ListCustomers);
        group.MapGet("/{id:guid}", GetCustomer);

        return endpoints;
    }

    private static async Task<IResult> ListCustomers(
        ICustomerService customers,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null)
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : pageSize;
        return Results.Ok(await customers.ListAsync(page, pageSize, search, cancellationToken));
    }

    private static async Task<IResult> GetCustomer(Guid id, ICustomerService customers, CancellationToken cancellationToken)
    {
        var customer = await customers.GetByIdAsync(id, cancellationToken);
        return customer is null ? Results.NotFound() : Results.Ok(customer);
    }
}
