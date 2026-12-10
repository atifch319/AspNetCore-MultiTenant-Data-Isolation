using Microsoft.EntityFrameworkCore;
using MultiTenant.Domain.Interfaces;
using MultiTenant.Infrastructure.Data;

namespace MultiTenant.Infrastructure.Tenancy;

public sealed class TenantMembershipValidator : ITenantMembershipValidator
{
    private readonly AppDbContext _db;

    public TenantMembershipValidator(AppDbContext db)
    {
        _db = db;
    }

    public async Task<MembershipValidationResult> ValidateAsync(
        Guid userId,
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        // Membership checks intentionally ignore tenant query filters (platform catalog tables).
        var membership = await _db.TenantMemberships
            .AsNoTracking()
            .Include(m => m.Tenant)
            .FirstOrDefaultAsync(m => m.UserId == userId && m.TenantId == tenantId, cancellationToken);

        if (membership is null)
        {
            return new MembershipValidationResult(false, null, "User is not a member of the requested tenant.");
        }

        if (!membership.IsActive)
        {
            return new MembershipValidationResult(false, null, "Tenant membership is inactive. JWT alone does not prove current membership.");
        }

        if (membership.Tenant is null || !membership.Tenant.IsActive)
        {
            return new MembershipValidationResult(false, null, "Tenant is inactive.");
        }

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return new MembershipValidationResult(false, null, "User is inactive.");
        }

        return new MembershipValidationResult(true, membership.Role, null);
    }

    public async Task<IReadOnlyList<MembershipInfo>> GetActiveMembershipsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TenantMemberships
            .AsNoTracking()
            .Include(m => m.Tenant)
            .Where(m => m.UserId == userId)
            .Select(m => new MembershipInfo(
                m.TenantId,
                m.Tenant!.Name,
                m.Role,
                m.Tenant.IsActive,
                m.IsActive))
            .ToListAsync(cancellationToken);
    }
}
