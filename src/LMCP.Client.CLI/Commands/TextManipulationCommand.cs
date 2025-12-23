using System.Net;
using System.Net.Sockets;
using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Utilities;
using ModelContextProtocol.Client;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

/// <summary>
/// Command for text manipulation using LMCP MCP tools
/// </summary>
public class TextManipulationCommand : AsyncCommand<TextManipulationOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, TextManipulationOptions settings)
    {
        try
        {
            if (string.IsNullOrEmpty(settings.Command))
            {
                AnsiConsole.MarkupLine("[red]Error: Command is required (replace, append, prepend, insert).[/]");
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
                ["path"] = settings.FilePath
            };

            switch (settings.Command.ToLower())
            {
                case "replace":
                    if (string.IsNullOrEmpty(settings.OldText))
                    {
                        AnsiConsole.MarkupLine("[red]Error: --old-text is required for replace command.[/]");
                        return 1;
                    }
                    toolName = "replace_text";
                    args["oldText"] = settings.OldText;
                    args["newText"] = settings.Text;
                    AnsiConsole.WriteLine($"📝 Replacing text in {settings.FilePath}...");
                    break;

                case "append":
                    toolName = "append_text";
                    args["content"] = settings.Text;
                    AnsiConsole.WriteLine($"📝 Appending text to {settings.FilePath}...");
                    break;

                case "prepend":
                    toolName = "prepend_text";
                    args["content"] = settings.Text;
                    AnsiConsole.WriteLine($"📝 Prepending text to {settings.FilePath}...");
                    break;

                case "insert":
                    toolName = "insert_text";
                    args["content"] = settings.Text;
                    args["line"] = settings.LineNumber;
                    AnsiConsole.WriteLine($"📝 Inserting text in {settings.FilePath} at line {settings.LineNumber}...");
                    break;

                default:
                    AnsiConsole.MarkupLine($"[red]Error: Unknown command '{settings.Command}'. Use: replace, append, prepend, insert.[/]");
                    return 1;
            }

            var result = await client.CallToolAsync(toolName, args);
            ToolResponseFormatter.Format(result, toolName);

            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during text manipulation: {ex.Message}");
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