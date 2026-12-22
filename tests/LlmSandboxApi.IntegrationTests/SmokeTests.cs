using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Lupira.Testing.Auth;
using Xunit;

namespace LlmSandboxApi.IntegrationTests;

/// <summary>Boot smoke: the app starts in-process, serves health + OpenAPI anonymously, and gates /mcp behind the service policy.</summary>
public sealed class SmokeTests(LlmSandboxApiTestFactory factory) : IClassFixture<LlmSandboxApiTestFactory>
{
    [Fact]
    public async Task Livez_is_ok()
    {
        var resp = await factory.CreateClient().GetAsync("/livez");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task OpenApi_document_is_served()
    {
        var resp = await factory.CreateClient().GetAsync("/openapi/v1.json");
        resp.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Mcp_without_a_token_is_unauthorized()
    {
        var resp = await factory.CreateClient().PostAsJsonAsync("/mcp", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Mcp_without_service_auth_configured_refuses_any_bearer()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.Mint("lupira-sandbox", "lupira-assistant-api-svc"));

        var resp = await client.PostAsJsonAsync("/mcp", new { });

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Mcp_through_the_tunnel_is_not_found()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/mcp") { Content = JsonContent.Create(new { }) };
        request.Headers.Add("CF-Ray", "test");

        var resp = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }
}
