using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MultiTenant.Domain.Entities;
using MultiTenant.Domain.Interfaces;
using MultiTenant.Application.Validation;

namespace MultiTenant.Infrastructure.Data.Interceptors;

/// <summary>
/// Additional safeguard for tracked tenant entities during SaveChanges.
/// Not a complete security boundary — ExecuteUpdate/ExecuteDelete, raw SQL,
/// and detached attach paths need separate protection.
/// </summary>
public sealed class TenantSaveChangesInterceptor : SaveChangesInterceptor
{
    private readonly ITenantContext _tenantContext;

    public TenantSaveChangesInterceptor(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ValidateTenantOwnedEntities(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ValidateTenantOwnedEntities(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ValidateTenantOwnedEntities(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        if (!_tenantContext.IsResolved)
        {
            var pendingTenantOwned = context.ChangeTracker.Entries()
                .Any(e => e.Entity is Customer or Order && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);

            if (pendingTenantOwned)
            {
                throw new MissingTenantContextException();
            }

            return;
        }

        var tenantId = _tenantContext.TenantId!.Value;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is not (Customer or Order))
            {
                continue;
            }

            var currentTenantId = entry.Property(nameof(Customer.TenantId)).CurrentValue as Guid?
                ?? throw new TenantOwnershipException("TenantId is required on tenant-owned entities.");

            if (entry.State == EntityState.Added)
            {
                if (currentTenantId != tenantId)
                {
                    throw new TenantOwnershipException("Cannot create tenant-owned data for a different tenant.");
                }

                entry.Property(nameof(Customer.TenantId)).CurrentValue = tenantId;
            }
            else if (entry.State is EntityState.Modified or EntityState.Deleted)
            {
                var originalTenantId = entry.Property(nameof(Customer.TenantId)).OriginalValue as Guid?;
                if (originalTenantId != tenantId || currentTenantId != tenantId)
                {
                    throw new TenantOwnershipException("Cannot modify or reassign TenantId across tenants.");
                }

                // Preserve TenantId even if a client attempted to change it on a tracked entity.
                entry.Property(nameof(Customer.TenantId)).CurrentValue = originalTenantId;
                entry.Property(nameof(Customer.TenantId)).IsModified = false;
            }
        }
    }
}
