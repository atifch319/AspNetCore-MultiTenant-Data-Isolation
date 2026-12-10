using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using MultiTenant.Application.Authorization;
using MultiTenant.Domain.Interfaces;

namespace MultiTenant.Infrastructure.Tenancy;

/// <summary>
/// Resolves requested tenant selection from authenticated claims and optional header/query.
/// The selected ID is never trusted until membership validation succeeds.
/// </summary>
public sealed class HttpTenantResolver : ITenantResolver
{
    public const string TenantHeaderName = "X-Tenant-Id";
    public const string TenantQueryName = "tenantId";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpTenantResolver(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<TenantResolutionResult> ResolveAsync(CancellationToken cancellationToken = default)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext?.User?.Identity?.IsAuthenticated != true)
        {
            return Task.FromResult(new TenantResolutionResult(false, null, null, "User is not authenticated."));
        }

        var userIdValue = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContext.User.FindFirstValue(AuthClaims.UserId);

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Task.FromResult(new TenantResolutionResult(false, null, null, "Authenticated user id claim is missing or invalid."));
        }

        Guid? requestedTenantId = null;

        if (httpContext.Request.Headers.TryGetValue(TenantHeaderName, out var headerValues)
            && Guid.TryParse(headerValues.FirstOrDefault(), out var headerTenantId))
        {
            requestedTenantId = headerTenantId;
        }
        else if (httpContext.Request.Query.TryGetValue(TenantQueryName, out var queryValues)
            && Guid.TryParse(queryValues.FirstOrDefault(), out var queryTenantId))
        {
            requestedTenantId = queryTenantId;
        }
        else if (Guid.TryParse(httpContext.User.FindFirstValue(AuthClaims.TenantId), out var claimTenantId))
        {
            requestedTenantId = claimTenantId;
        }

        if (requestedTenantId is null)
        {
            return Task.FromResult(new TenantResolutionResult(false, null, userId, "No tenant selection was provided."));
        }

        // Selection only — membership validation happens next in middleware.
        return Task.FromResult(new TenantResolutionResult(true, requestedTenantId, userId, null));
    }
}
