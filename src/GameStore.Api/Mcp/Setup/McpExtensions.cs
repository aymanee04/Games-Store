using GameStore.Api.AI.McpTools;
using GameStore.Api.Mcp.Audit;
using GameStore.Api.Mcp.Prompts;
using GameStore.Api.Mcp.Ressources;
using GameStore.Api.Mcp.Tools;

namespace GameStore.Api.Mcp.Setup;

public static class McpExtensions
{
    /// Registers the MCP server (tools, resources, prompts), API-key login and the audit log.
    public static IServiceCollection AddGameStoreMcp(this IServiceCollection services)
    {
        services.AddAssistantMcpClient();
        services.AddScoped<IMcpAuditService, McpAuditService>();

        services.AddMcpServer()
            .WithHttpTransport(options =>
            {
                // Stateless: every HTTP request is self-contained, with no session to keep.
                // Each call gets its own DI scope, which the scoped services need.
                options.Stateless = true;
            })
            .AddMcpAudit()
            .WithTools<GameCatalogMcpTools>()
            .WithTools<GameManagementMcpTools>()
            .WithResources<GameCatalogResources>()
            .WithPrompts<GamePrompts>();

        return services;
    }

    public static IEndpointConventionBuilder MapGameStoreMcp(this WebApplication app) =>
        app.MapMcp("/mcp");
}
