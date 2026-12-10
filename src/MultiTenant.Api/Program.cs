using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using MultiTenant.Api.Authorization;
using MultiTenant.Api.Endpoints;
using MultiTenant.Api.Middleware;
using MultiTenant.Application.Authorization;
using MultiTenant.Demo.VulnerableExamples;
using MultiTenant.Infrastructure;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "MultiTenant.Api")
        .WriteTo.Console());

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddMultiTenantInfrastructure(builder.Configuration);
    builder.Services.AddVulnerableDemo(builder.Configuration);

    var signingKey = builder.Configuration["Jwt:SigningKey"]
        ?? throw new InvalidOperationException("Jwt:SigningKey must be configured via environment variables or user secrets.");

    if (builder.Environment.IsProduction())
    {
        if (signingKey.Contains("DEV_ONLY", StringComparison.OrdinalIgnoreCase)
            || signingKey.Contains("REPLACE", StringComparison.OrdinalIgnoreCase)
            || signingKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Production startup rejected: configure a strong Jwt:SigningKey via environment variables or secrets. Placeholder/dev keys are not allowed.");
        }
    }

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ClockSkew = TimeSpan.FromMinutes(1)
            };
        });

    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy(AuthPolicies.TenantMember, policy =>
            policy.RequireAuthenticatedUser().AddRequirements(new TenantMemberRequirement()));
        options.AddPolicy(AuthPolicies.TenantAdministrator, policy =>
            policy.RequireAuthenticatedUser().AddRequirements(new TenantAdministratorRequirement()));
        options.AddPolicy(AuthPolicies.PlatformAdministrator, policy =>
            policy.RequireAuthenticatedUser().AddRequirements(new PlatformAdministratorRequirement()));
    });

    // Scoped: handlers depend on request-scoped ITenantContext.
    builder.Services.AddScoped<IAuthorizationHandler, TenantMemberHandler>();
    builder.Services.AddScoped<IAuthorizationHandler, TenantAdministratorHandler>();
    builder.Services.AddScoped<IAuthorizationHandler, PlatformAdministratorHandler>();
    builder.Services.AddScoped<IAuthorizationHandler, TenantResourceHandler>();

    builder.Services.AddOpenApi();
    builder.Services.AddProblemDetails();
    builder.Services.AddHealthChecks()
        .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

    var app = builder.Build();

    var vulnerableOptions = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<VulnerableDemoOptions>>();
    VulnerableOrderEndpoints.EnsureVulnerableDemoIsSafe(app.Environment, vulnerableOptions, app.Logger);

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }

    app.UseSerilogRequestLogging();
    app.UseAuthentication();
    app.UseMiddleware<TenantContextMiddleware>();
    app.UseAuthorization();

    app.MapHealthChecks("/health");
    app.MapDevAuthEndpoints(app.Environment);
    app.MapTenantEndpoints();
    app.MapOrderEndpoints();
    app.MapCustomerEndpoints();
    app.MapReportEndpoints();

    if (vulnerableOptions.Value.Enabled && !app.Environment.IsProduction())
    {
        app.MapVulnerableDemoEndpoints();
        app.Logger.LogWarning("Vulnerable demo routes mapped under /api/vulnerable (Development opt-in only).");
    }

    await app.Services.InitializeDatabaseAsync();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
