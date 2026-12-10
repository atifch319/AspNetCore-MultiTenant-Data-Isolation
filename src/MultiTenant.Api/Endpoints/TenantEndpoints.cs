using System.Security.Claims;
using MultiTenant.Application.Authorization;
using MultiTenant.Application.Dtos;
using MultiTenant.Domain.Interfaces;

namespace MultiTenant.Api.Endpoints;

public static class TenantEndpoints
{
    public static IEndpointRouteBuilder MapTenantEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/tenants/my-memberships", async (
                ClaimsPrincipal user,
                ITenantMembershipValidator membershipValidator,
                CancellationToken cancellationToken) =>
            {
                var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? user.FindFirstValue(AuthClaims.UserId);

                if (!Guid.TryParse(userIdValue, out var userId))
                {
                    return Results.Unauthorized();
                }

                var memberships = await membershipValidator.GetActiveMembershipsAsync(userId, cancellationToken);
                var dtos = memberships
                    .Select(m => new TenantMembershipDto(m.TenantId, m.TenantName, m.Role, m.TenantIsActive, m.MembershipIsActive))
                    .ToList();

                return Results.Ok(dtos);
            })
            .WithTags("Tenants")
            .RequireAuthorization();

        return endpoints;
    }
}
