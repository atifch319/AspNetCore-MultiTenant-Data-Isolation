using MultiTenant.Application.Dtos;
using MultiTenant.Infrastructure.Security;

namespace MultiTenant.Api.Endpoints;

public static class DevAuthEndpoints
{
    public static IEndpointRouteBuilder MapDevAuthEndpoints(this IEndpointRouteBuilder endpoints, IHostEnvironment environment)
    {
        if (environment.IsProduction())
        {
            return endpoints;
        }

        endpoints.MapPost("/api/dev/token", async (
                DevTokenRequest request,
                DevTokenService tokens,
                CancellationToken cancellationToken) =>
            {
                var response = await tokens.IssueAsync(request, cancellationToken);
                return response is null
                    ? Results.BadRequest(new { error = "Unknown user or unauthorized tenant selection." })
                    : Results.Ok(response);
            })
            .WithTags("Development Authentication")
            .AllowAnonymous();

        return endpoints;
    }
}
