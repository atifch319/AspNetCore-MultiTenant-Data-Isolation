namespace MultiTenant.Domain.Interfaces;

/// <summary>
/// Resolves the requested tenant selection for the current authenticated user.
/// A supplied tenant ID is a selection request only — membership must still be validated.
/// </summary>
public interface ITenantResolver
{
    Task<TenantResolutionResult> ResolveAsync(CancellationToken cancellationToken = default);
}

public sealed record TenantResolutionResult(
    bool Succeeded,
    Guid? TenantId,
    Guid? UserId,
    string? FailureReason);
