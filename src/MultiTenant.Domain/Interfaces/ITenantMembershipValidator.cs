using MultiTenant.Domain.Enums;

namespace MultiTenant.Domain.Interfaces;

/// <summary>
/// Validates that a user has an active membership in an active tenant.
/// A previously issued JWT does not prove current membership — check the database.
/// </summary>
public interface ITenantMembershipValidator
{
    Task<MembershipValidationResult> ValidateAsync(
        Guid userId,
        Guid tenantId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MembershipInfo>> GetActiveMembershipsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}

public sealed record MembershipValidationResult(
    bool IsValid,
    TenantRole? Role,
    string? FailureReason);

public sealed record MembershipInfo(
    Guid TenantId,
    string TenantName,
    TenantRole Role,
    bool TenantIsActive,
    bool MembershipIsActive);
