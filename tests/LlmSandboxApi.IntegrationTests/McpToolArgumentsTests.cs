using Lupira.Auth.Service.AspNetCore;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace LlmSandboxApi.IntegrationTests;

/// <summary>Every tool refuses an argument its schema doesn't declare, before it runs (so this has no side effects).
/// The rules themselves are tested in Lupira.Mcp.</summary>
public sealed class McpToolArgumentsTests(LlmSandboxApiTestFactory factory) : IClassFixture<LlmSandboxApiTestFactory>
{
    private async Task<McpClient> ConnectAsync()
    {
        var http = factory.CreateClient();
        http.DefaultRequestHeaders.Add(ServiceAuthHandler.DevHeaderName, "test");
        var transport = new HttpClientTransport(
            new HttpClientTransportOptions { Endpoint = new Uri(http.BaseAddress!, "/mcp"), TransportMode = HttpTransportMode.StreamableHttp },
            http, ownsHttpClient: true);
        return await McpClient.CreateAsync(transport);
    }

    [Fact]
    public async Task Every_tool_rejects_an_undeclared_argument()
    {
        await using var mcp = await ConnectAsync();
        var tools = await mcp.ListToolsAsync();
        Assert.NotEmpty(tools);
        foreach (var tool in tools)
        {
            var result = await mcp.CallToolAsync(tool.Name, new Dictionary<string, object?> { ["__undeclared"] = 1 });

            Assert.True(result.IsError, tool.Name);
            var text = Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
            Assert.StartsWith($"Invalid arguments for '{tool.Name}': unknown __undeclared", text);
        }
    }
}
