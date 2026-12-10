using Microsoft.EntityFrameworkCore;
using MultiTenant.Domain.Entities;
using MultiTenant.Domain.Interfaces;

namespace MultiTenant.Infrastructure.Data;

/// <summary>
/// Tenant-aware DbContext. TenantId is instance state read by query filters so
/// EF Core parameterizes it correctly instead of baking a constant into the model cache.
/// Do not pool this DbContext unless tenant state is reset on every lease.
/// </summary>
public sealed class AppDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    /// <summary>
    /// Instance property used by HasQueryFilter. Must not be captured as a compile-time constant.
    /// </summary>
    public Guid CurrentTenantId => _tenantContext.TenantId ?? Guid.Empty;

    public bool HasTrustedTenant => _tenantContext.IsResolved;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<TenantMembership> TenantMemberships => Set<TenantMembership>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Global query filters use the DbContext instance property so EF parameterizes CurrentTenantId.
        // Filters are a default safeguard — IgnoreQueryFilters, ExecuteUpdate/Delete, raw SQL commands,
        // and detached entity attach paths can bypass them and need separate protection.
        modelBuilder.Entity<Customer>().HasQueryFilter(c => HasTrustedTenant && c.TenantId == CurrentTenantId);
        modelBuilder.Entity<Order>().HasQueryFilter(o => HasTrustedTenant && o.TenantId == CurrentTenantId);
    }
}
