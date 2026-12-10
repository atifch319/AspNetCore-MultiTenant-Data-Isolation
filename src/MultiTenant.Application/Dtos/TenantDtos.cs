using MultiTenant.Domain.Enums;

namespace MultiTenant.Application.Dtos;

public sealed record TenantMembershipDto(
    Guid TenantId,
    string TenantName,
    TenantRole Role,
    bool TenantIsActive,
    bool MembershipIsActive);

public sealed record DevTokenRequest(
    string UserName,
    Guid? TenantId = null);

public sealed record DevTokenResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    Guid UserId,
    Guid? SelectedTenantId,
    IReadOnlyList<TenantMembershipDto> Memberships);
