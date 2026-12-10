using Microsoft.AspNetCore.Authorization;
using MultiTenant.Application.Authorization;
using MultiTenant.Domain.Enums;
using MultiTenant.Domain.Interfaces;

namespace MultiTenant.Api.Authorization;

public sealed class TenantMemberRequirement : IAuthorizationRequirement;

public sealed class TenantAdministratorRequirement : IAuthorizationRequirement;

public sealed class PlatformAdministratorRequirement : IAuthorizationRequirement;

public sealed class TenantMemberHandler : AuthorizationHandler<TenantMemberRequirement>
{
    private readonly ITenantContext _tenantContext;

    public TenantMemberHandler(ITenantContext tenantContext) => _tenantContext = tenantContext;

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, TenantMemberRequirement requirement)
    {
        if (_tenantContext.IsResolved && _tenantContext.TenantId != Guid.Empty)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public sealed class TenantAdministratorHandler : AuthorizationHandler<TenantAdministratorRequirement>
{
    private readonly ITenantContext _tenantContext;

    public TenantAdministratorHandler(ITenantContext tenantContext) => _tenantContext = tenantContext;

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, TenantAdministratorRequirement requirement)
    {
        if (_tenantContext.IsResolved
            && _tenantContext.TenantId != Guid.Empty
            && _tenantContext.Role == TenantRole.Administrator)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public sealed class PlatformAdministratorHandler : AuthorizationHandler<PlatformAdministratorRequirement>
{
    private readonly ITenantContext _tenantContext;

    public PlatformAdministratorHandler(ITenantContext tenantContext) => _tenantContext = tenantContext;

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PlatformAdministratorRequirement requirement)
    {
        if (_tenantContext.IsPlatformAdministrator
            || string.Equals(context.User.FindFirst(AuthClaims.IsPlatformAdmin)?.Value, "true", StringComparison.OrdinalIgnoreCase))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// Resource-based authorization: caller may only access resources owned by the trusted tenant.
/// </summary>
public sealed class TenantResourceRequirement : IAuthorizationRequirement;

public sealed class TenantResourceHandler : AuthorizationHandler<TenantResourceRequirement, Guid>
{
    private readonly ITenantContext _tenantContext;

    public TenantResourceHandler(ITenantContext tenantContext) => _tenantContext = tenantContext;

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        TenantResourceRequirement requirement,
        Guid resourceTenantId)
    {
        if (_tenantContext.IsResolved && _tenantContext.TenantId == resourceTenantId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
