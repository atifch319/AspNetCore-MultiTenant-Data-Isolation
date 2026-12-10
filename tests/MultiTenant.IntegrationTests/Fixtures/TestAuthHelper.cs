using System.Net.Http.Headers;
using System.Net.Http.Json;
using MultiTenant.Application.Dtos;

namespace MultiTenant.IntegrationTests.Fixtures;

public static class TestAuthHelper
{
    public static async Task<string> GetTokenAsync(HttpClient client, string userName, Guid? tenantId = null)
    {
        var response = await client.PostAsJsonAsync("/api/dev/token", new DevTokenRequest(userName, tenantId));
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<DevTokenResponse>();
        return payload?.AccessToken ?? throw new InvalidOperationException("Token missing.");
    }

    public static async Task<HttpClient> CreateAuthenticatedClientAsync(
        MultiTenantWebApplicationFactory factory,
        string userName,
        Guid? tenantId = null)
    {
        var client = factory.CreateClient();
        var token = await GetTokenAsync(client, userName, tenantId);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (tenantId.HasValue)
        {
            client.DefaultRequestHeaders.Add("X-Tenant-Id", tenantId.Value.ToString());
        }

        return client;
    }
}
