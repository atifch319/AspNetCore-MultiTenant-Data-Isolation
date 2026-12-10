using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using MultiTenant.Application.Dtos;
using MultiTenant.Infrastructure.Data;
using MultiTenant.SecurityTests.Fixtures;

namespace MultiTenant.SecurityTests;

/// <summary>
/// Focused security proof: Tenant A cannot read Tenant B's order.
/// Linked from examples/QuickStart.
/// </summary>
[Collection(SecuritySqlServerCollection.Name)]
public sealed class CrossTenantReadSecurityTests
{
    private readonly SecuritySqlServerFixture _fixture;

    public CrossTenantReadSecurityTests(SecuritySqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task TenantA_cannot_read_TenantB_order()
    {
        await using var factory = new SecurityWebAppFactory(_fixture.ConnectionString);
        var client = factory.CreateClient();

        var tokenResponse = await client.PostAsJsonAsync(
            "/api/dev/token",
            new DevTokenRequest("TenantAUser", SeedIds.TenantAId));
        tokenResponse.EnsureSuccessStatusCode();
        var token = await tokenResponse.Content.ReadFromJsonAsync<DevTokenResponse>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        client.DefaultRequestHeaders.Add("X-Tenant-Id", SeedIds.TenantAId.ToString());

        var response = await client.GetAsync($"/api/orders/{SeedIds.TenantBOrder1Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound,
            "authenticated Tenant A must not learn that Tenant B's order exists");
    }

    [Fact]
    public async Task Client_supplied_tenant_cannot_override_trusted_membership()
    {
        await using var factory = new SecurityWebAppFactory(_fixture.ConnectionString);
        var client = factory.CreateClient();

        var tokenResponse = await client.PostAsJsonAsync(
            "/api/dev/token",
            new DevTokenRequest("TenantAUser", SeedIds.TenantAId));
        var token = await tokenResponse.Content.ReadFromJsonAsync<DevTokenResponse>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        client.DefaultRequestHeaders.Add("X-Tenant-Id", SeedIds.TenantBId.ToString());

        var response = await client.GetAsync("/api/orders");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}

file sealed class SecurityWebAppFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public SecurityWebAppFactory(string connectionString) => _connectionString = connectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:MultiTenantSecurityDemo", _connectionString);
        builder.UseSetting("Jwt:Issuer", "MultiTenantSecurityDemo");
        builder.UseSetting("Jwt:Audience", "MultiTenantSecurityDemo.Api");
        builder.UseSetting("Jwt:SigningKey", "DEV_ONLY_REPLACE_WITH_USER_SECRETS_OR_ENV_VAR_32CHARS_MIN");
        builder.UseSetting("VulnerableDemo:Enabled", "false");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:MultiTenantSecurityDemo"] = _connectionString,
                ["Jwt:Issuer"] = "MultiTenantSecurityDemo",
                ["Jwt:Audience"] = "MultiTenantSecurityDemo.Api",
                ["Jwt:SigningKey"] = "DEV_ONLY_REPLACE_WITH_USER_SECRETS_OR_ENV_VAR_32CHARS_MIN",
                ["VulnerableDemo:Enabled"] = "false"
            });
        });
    }
}
