using System.Net.Sockets;
using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Utilities;
using ModelContextProtocol.Client;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

/// <summary>
/// Command for code structure analysis using LMCP MCP tools
/// </summary>
public class CodeStructureCommand : AsyncCommand<CodeStructureOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, CodeStructureOptions settings)
    {
        try
        {
            if (string.IsNullOrEmpty(settings.Command))
            {
                AnsiConsole.MarkupLine("[red]Error: Command is required (list, extract).[/]");
                return 1;
            }

            if (string.IsNullOrEmpty(settings.FilePath))
            {
                AnsiConsole.MarkupLine("[red]Error: --file is required.[/]");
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

            string toolName;
            var args = new Dictionary<string, object?>
            {
                ["path"] = Path.GetFullPath(settings.FilePath)
            };

            switch (settings.Command.ToLower())
            {
                case "list":
                    toolName = "list_classes";
                    AnsiConsole.WriteLine($"🔍 Listing classes in {settings.FilePath}...");
                    break;

                case "extract":
                    if (string.IsNullOrEmpty(settings.ClassName))
                    {
                        // Bulk extraction mode - extract all classes
                        toolName = "extract_classes_to_files";
                        args["sourcePath"] = Path.GetFullPath(settings.FilePath);
                        args["removeFromSource"] = true;
                        args["deleteEmptySource"] = true;
                        AnsiConsole.WriteLine($"🔍 Bulk extracting all classes from {settings.FilePath}...");
                    }
                    else
                    {
                        // Single class extraction
                        toolName = "extract_class_to_file";
                        args["path"] = Path.GetFullPath(settings.FilePath);
                        args["className"] = settings.ClassName;
                        args["destinationDir"] = settings.OutputPath ?? Path.GetDirectoryName(Path.GetFullPath(settings.FilePath));
                        args["removeFromOriginal"] = true; // Remove from source for single extraction
                        AnsiConsole.WriteLine($"🔍 Extracting class '{settings.ClassName}' from {settings.FilePath}...");
                    }
                    break;

                default:
                    AnsiConsole.MarkupLine($"[red]Error: Unknown command '{settings.Command}'. Use: list, extract.[/]");
                    return 1;
            }

            var result = await client.CallToolAsync(toolName, args);
            ToolResponseFormatter.Format(result, toolName);

            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during code structure operation: {ex.Message}");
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