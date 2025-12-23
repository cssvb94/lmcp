using System.Net.Sockets;
using LMCP.Client.CLI.Models;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

// Firm Rule: This CLI client ONLY uses MCP SSE protocol for debugging LMCP SSE Server.
// No direct HTTP requests, curl, or external tools allowed - all interactions via SSE.

public class ListToolsCommand : AsyncCommand<ListOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, ListOptions settings)
    {
        // Check if LMCP server is running on the specified port
        var endpointUri = new Uri(settings.Url);
        if (!IsServerRunning(endpointUri))
        {
            AnsiConsole.WriteLine($"LMCP server is not running on port {endpointUri.Port}.");
            return 1;
        }

        await AnsiConsole.Status()
            .StartAsync("Connecting to MCP server...", async ctx =>
            {
                try
                {
                    var options = new HttpClientTransportOptions
                    {
                        Endpoint = new Uri(settings.Url)
                    };
                    // Firm rule: ONLY use MCP SSE protocol
                    if (!options.Endpoint.ToString().EndsWith("/sse"))
                        throw new InvalidOperationException("Only MCP SSE protocol is allowed for server connections.");

                    var transport = new HttpClientTransport(options);
                    await using var client = await McpClient.CreateAsync(transport, new McpClientOptions
                    {
                        ClientInfo = new Implementation { Name = "LMCP-CLI", Version = "1.0.0" }
                    });

                    // Check LMCP health status before using any tool
                    if (!await CheckServerHealthAsync(client))
                    {
                        AnsiConsole.MarkupLine("[red]Aborting due to server health check failure.[/]");
                        return;
                    }

                    AnsiConsole.MarkupLine(
                        $"[green]Connected to {client.ServerInfo?.Name} ({client.ServerInfo?.Version})[/]");

                    var tools = await client.ListToolsAsync();

                    var table = new Table();
                    table.AddColumn("Name");
                    table.AddColumn("Description");

                    foreach (var tool in tools) table.AddRow(tool.Name, tool.Description ?? "[grey]N/A[/]");

                    AnsiConsole.Write(table);
                }
                catch (Exception ex)
                {
                    AnsiConsole.WriteException(ex);
                }
            });

        return 0;
    }

    private static bool IsServerRunning(Uri endpoint)
    {
        try
        {
            using var client = new TcpClient();
            var result = client.BeginConnect(endpoint.Host, endpoint.Port, null, null);
            var success = result.AsyncWaitHandle.WaitOne(1000);
            client.EndConnect(result);
            return success;
        }
        catch
        {
            return false;
        }
    }

    // Health check must use MCP SSE protocol exclusively
    private static async Task<bool> CheckServerHealthAsync(McpClient client)
    {
        try
        {
            var args = new Dictionary<string, object?> { ["message"] = "health_check" };
            await client.CallToolAsync("echo", args); // SSE-only tool call
            return true;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine("[red]LMCP server health check failed (via SSE): {0}[/]", ex.Message);
            return false;
        }
    }
}