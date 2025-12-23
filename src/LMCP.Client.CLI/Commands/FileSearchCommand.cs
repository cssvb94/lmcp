using System.Net;
using System.Net.Sockets;
using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Utilities;
using ModelContextProtocol.Client;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

/// <summary>
/// Command for searching files using LMCP MCP tools
/// </summary>
public class FileSearchCommand : AsyncCommand<FileSearchOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, FileSearchOptions settings)
    {
        try
        {
            if (string.IsNullOrEmpty(settings.Path))
            {
                AnsiConsole.MarkupLine("[red]Error: Path is required.[/]");
                return 1;
            }

            var options = new HttpClientTransportOptions { Endpoint = new Uri("http://localhost:5000/sse") };

            // Check if LMCP server is running on port 5000
            if (!IsServerRunning(options.Endpoint))
            {
                AnsiConsole.WriteLine("LMCP server is not running on port 5000.");
                return 1;
            }

            var transport = new HttpClientTransport(options);
            await using var client = await McpClient.CreateAsync(transport);

            // Check LMCP health status before using any tool
            if (!await CheckServerHealthAsync(client))
            {
                return 1;
            }

            AnsiConsole.WriteLine($"🔍 Searching for files matching '{settings.Pattern}' in {settings.Path}...");

            var args = new Dictionary<string, object?>
            {
                ["path"] = settings.Path,
                ["pattern"] = settings.Pattern,
                ["recursive"] = settings.Recursive
            };

            var result = await client.CallToolAsync("search_files", args);
            ToolResponseFormatter.Format(result, "search_files");

            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during file search: {ex.Message}");
            return 1;
        }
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
            AnsiConsole.WriteLine("LMCP server health check passed (via SSE).");
            return true;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"LMCP server health check failed (via SSE): {ex.Message}");
            return false;
        }
    }
}