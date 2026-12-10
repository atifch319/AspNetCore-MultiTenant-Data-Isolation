using MultiTenant.Application.Authorization;
using MultiTenant.Domain.Enums;
using MultiTenant.Domain.Interfaces;
using MultiTenant.Infrastructure.Tenancy;

namespace MultiTenant.Api.Middleware;

/// <summary>
/// After authentication: resolve tenant selection, validate active membership, establish trusted context.
/// Fail closed — never fall back to unrestricted access.
/// </summary>
public sealed class TenantContextMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantContextMiddleware> _logger;

    public TenantContextMiddleware(RequestDelegate next, ILogger<TenantContextMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ITenantResolver resolver,
        ITenantMembershipValidator membershipValidator,
        ITenantContext tenantContext)
    {
        // Allow anonymous and explicit non-tenant endpoints.
        if (context.Request.Path.StartsWithSegments("/health")
            || context.Request.Path.StartsWithSegments("/openapi")
            || context.Request.Path.StartsWithSegments("/swagger")
            || context.Request.Path.StartsWithSegments("/api/dev/token")
            || context.Request.Path.StartsWithSegments("/api/tenants/my-memberships"))
        {
            await _next(context);
            return;
        }

        if (context.User.Identity?.IsAuthenticated != true)
        {
            await _next(context);
            return;
        }

        var isPlatformAdmin = string.Equals(
            context.User.FindFirst(AuthClaims.IsPlatformAdmin)?.Value,
            "true",
            StringComparison.OrdinalIgnoreCase);

        var resolution = await resolver.ResolveAsync(context.RequestAborted);
        if (!resolution.Succeeded || resolution.UserId is null)
        {
            // Platform admin may call privileged routes without a tenant; tenant routes still fail closed in services.
            if (isPlatformAdmin)
            {
                tenantContext.Set(Guid.Empty, resolution.UserId ?? Guid.Empty, TenantRole.Administrator, isPlatformAdministrator: true);
                await _next(context);
                return;
            }

            _logger.LogWarning(
                "Unauthorized tenant selection or missing tenant. UserId={UserId} Reason={Reason} CorrelationId={CorrelationId}",
                resolution.UserId,
                resolution.FailureReason,
                context.TraceIdentifier);

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = resolution.FailureReason ?? "Tenant context could not be established." });
            return;
        }

        var validation = await membershipValidator.ValidateAsync(
            resolution.UserId.Value,
            resolution.TenantId!.Value,
            context.RequestAborted);

        if (!validation.IsValid || validation.Role is null)
        {
            _logger.LogWarning(
                "Membership validation failed. UserId={UserId} TenantId={TenantId} Reason={Reason} CorrelationId={CorrelationId}",
                resolution.UserId,
                resolution.TenantId,
                validation.FailureReason,
                context.TraceIdentifier);

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = validation.FailureReason ?? "Membership validation failed." });
            return;
        }

        tenantContext.Set(resolution.TenantId.Value, resolution.UserId.Value, validation.Role.Value, isPlatformAdmin);

        _logger.LogInformation(
            "Trusted tenant context established. UserId={UserId} TenantId={TenantId} Role={Role} CorrelationId={CorrelationId}",
            resolution.UserId,
            resolution.TenantId,
            validation.Role,
            context.TraceIdentifier);

        await _next(context);
    }
}
