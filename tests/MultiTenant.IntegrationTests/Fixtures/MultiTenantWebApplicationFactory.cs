using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace MultiTenant.IntegrationTests.Fixtures;

public sealed class MultiTenantWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly bool _enableVulnerableDemo;

    public MultiTenantWebApplicationFactory(string connectionString, bool enableVulnerableDemo = false)
    {
        _connectionString = connectionString;
        _enableVulnerableDemo = enableVulnerableDemo;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // UseSetting has high precedence over appsettings.json (localhost,1433).
        builder.UseSetting("ConnectionStrings:MultiTenantSecurityDemo", _connectionString);
        builder.UseSetting("Jwt:Issuer", "MultiTenantSecurityDemo");
        builder.UseSetting("Jwt:Audience", "MultiTenantSecurityDemo.Api");
        builder.UseSetting("Jwt:SigningKey", "DEV_ONLY_REPLACE_WITH_USER_SECRETS_OR_ENV_VAR_32CHARS_MIN");
        builder.UseSetting("VulnerableDemo:Enabled", _enableVulnerableDemo ? "true" : "false");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:MultiTenantSecurityDemo"] = _connectionString,
                ["Jwt:Issuer"] = "MultiTenantSecurityDemo",
                ["Jwt:Audience"] = "MultiTenantSecurityDemo.Api",
                ["Jwt:SigningKey"] = "DEV_ONLY_REPLACE_WITH_USER_SECRETS_OR_ENV_VAR_32CHARS_MIN",
                ["VulnerableDemo:Enabled"] = _enableVulnerableDemo ? "true" : "false"
            });
        });
    }
}
