using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Protocol;

namespace GameStore.Api.Mcp.Audit;

public static class McpAuditFilters
{
    public static IMcpServerBuilder AddMcpAudit(this IMcpServerBuilder builder) =>
        builder.WithRequestFilters(filters =>
        {
            filters.AddCallToolFilter(next => async (context, ct) =>
            {
                var watch = Stopwatch.StartNew();
                CallToolResult? result = null;
                Exception? failure = null;
                try
                {
                    result = await next(context, ct);
                    return result;
                }
                catch (Exception ex)
                {
                    failure = ex;
                    throw;
                }
                finally
                {
                    var error = failure?.Message
                        ?? (result?.IsError == true
                            ? result.Content.OfType<TextContentBlock>().Select(b => b.Text).FirstOrDefault() ?? "error"
                            : null);
                    await RecordAsync(context.Services, "tool", context.Params.Name,
                        context.Params.Arguments, watch.Elapsed, error);
                }
            });

            filters.AddReadResourceFilter(next => async (context, ct) =>
            {
                var watch = Stopwatch.StartNew();
                Exception? failure = null;
                try { return await next(context, ct); }
                catch (Exception ex) { failure = ex; throw; }
                finally
                {
                    await RecordAsync(context.Services, "resource", context.Params.Uri,
                        null, watch.Elapsed, failure?.Message);
                }
            });

            filters.AddGetPromptFilter(next => async (context, ct) =>
            {
                var watch = Stopwatch.StartNew();
                Exception? failure = null;
                try { return await next(context, ct); }
                catch (Exception ex) { failure = ex; throw; }
                finally
                {
                    await RecordAsync(context.Services, "prompt", context.Params.Name,
                        context.Params.Arguments, watch.Elapsed, failure?.Message);
                }
            });
        });

    private static async Task RecordAsync(IServiceProvider? services, string kind, string? target,
        object? arguments, TimeSpan elapsed, string? error)
    {
        try
        {
            var audit = services?.GetService(typeof(IMcpAuditService)) as IMcpAuditService;
            if (audit is null) return;

            await audit.RecordAsync(new McpAuditRecord(
                UserId: "anonymous",
                UserName: null,
                Kind: kind,
                Target: string.IsNullOrWhiteSpace(target) ? "(unknown)" : target,
                ArgumentsJson: arguments is null ? null : JsonSerializer.Serialize(arguments),
                Succeeded: error is null,
                Error: error,
                DurationMs: (int)elapsed.TotalMilliseconds), CancellationToken.None);
        }
        catch (Exception ex)
        {
            (services?.GetService(typeof(ILoggerFactory)) as ILoggerFactory)
                ?.CreateLogger("McpAudit")
                .LogError(ex, "Could not write the MCP audit entry for {Kind} {Target}", kind, target);
        }
    }
}