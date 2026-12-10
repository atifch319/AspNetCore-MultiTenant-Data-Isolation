using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MultiTenant.Application.Services;
using MultiTenant.Application.Tenancy;
using MultiTenant.Domain.Interfaces;
using MultiTenant.Infrastructure.Data;
using MultiTenant.Infrastructure.Data.Interceptors;
using MultiTenant.Infrastructure.Security;
using MultiTenant.Infrastructure.Services;
using MultiTenant.Infrastructure.Tenancy;

namespace MultiTenant.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMultiTenantInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<TenantSaveChangesInterceptor>();
        services.AddScoped<ITenantResolver, HttpTenantResolver>();
        services.AddScoped<ITenantMembershipValidator, TenantMembershipValidator>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<TenantAwareBackgroundWork>();
        services.AddScoped<DevTokenService>();

        // Fail fast if the key is absent at startup; still resolve the value at options-build
        // time so WebApplicationFactory / UseSetting overrides are honored.
        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("MultiTenantSecurityDemo")))
        {
            throw new InvalidOperationException("Connection string 'MultiTenantSecurityDemo' is missing.");
        }

        // Scoped DbContext (not pooled): tenant state lives on the context instance for query filters.
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            var connectionString = sp.GetRequiredService<IConfiguration>()
                .GetConnectionString("MultiTenantSecurityDemo")
                ?? throw new InvalidOperationException("Connection string 'MultiTenantSecurityDemo' is missing.");

            options.UseSqlServer(connectionString);
            options.AddInterceptors(sp.GetRequiredService<TenantSaveChangesInterceptor>());
        });

        return services;
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var connectionString = configuration.GetConnectionString("MultiTenantSecurityDemo")
            ?? throw new InvalidOperationException("Connection string 'MultiTenantSecurityDemo' is missing.");

        // Seed with a context that has no SaveChanges interceptor so startup can insert
        // deterministic demo rows without an authenticated tenant context.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var db = new AppDbContext(options, new TenantContext());
        await db.Database.EnsureCreatedAsync(cancellationToken);

        if (!await db.Tenants.AnyAsync(cancellationToken))
        {
            db.Tenants.AddRange(DemoSeedData.Tenants);
            db.Users.AddRange(DemoSeedData.Users);
            db.TenantMemberships.AddRange(DemoSeedData.Memberships);
            db.Customers.AddRange(DemoSeedData.Customers);
            db.Orders.AddRange(DemoSeedData.Orders);
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
