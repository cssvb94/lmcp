using System.Net;
using System.Net.Sockets;
using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Utilities;
using ModelContextProtocol.Client;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

/// <summary>
/// Command for NuGet security analysis using LMCP MCP tools
/// </summary>
public class NuGetSecurityCommand : AsyncCommand<NuGetSecurityOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, NuGetSecurityOptions settings)
    {
        try
        {
            if (string.IsNullOrEmpty(settings.Command) || string.IsNullOrEmpty(settings.TargetPath))
            {
                AnsiConsole.MarkupLine("[red]Error: Command and target path are required.[/]");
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

            switch (settings.Command.ToLower())
            {
                case "scan":
                    return await ExecuteDependencyScan(client, settings);

                case "licenses":
                    return await ExecuteLicenseCheck(client, settings);

                case "audit":
                    return await ExecuteSecurityAudit(client, settings);

                default:
                    AnsiConsole.MarkupLine($"[red]Error: Unknown command '{settings.Command}'. Use: scan, licenses, audit.[/]");
                    return 1;
            }
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during NuGet security analysis: {ex.Message}");
            return 1;
        }
    }

    private async Task<int> ExecuteDependencyScan(McpClient client, NuGetSecurityOptions settings)
    {
        AnsiConsole.WriteLine($"🔍 Scanning NuGet dependencies in {settings.TargetPath}...");

        var args = new Dictionary<string, object?>
        {
            ["targetPath"] = settings.TargetPath
        };

        var result = await client.CallToolAsync("scan_dependencies", args);
        ToolResponseFormatter.Format(result, "scan_dependencies");

        return 0;
    }

    private async Task<int> ExecuteLicenseCheck(McpClient client, NuGetSecurityOptions settings)
    {
        AnsiConsole.WriteLine($"📋 Checking licenses in {settings.TargetPath}...");

        var args = new Dictionary<string, object?>
        {
            ["targetPath"] = settings.TargetPath
        };

        var result = await client.CallToolAsync("check_licenses", args);
        ToolResponseFormatter.Format(result, "check_licenses");

        return 0;
    }

    private async Task<int> ExecuteSecurityAudit(McpClient client, NuGetSecurityOptions settings)
    {
        AnsiConsole.WriteLine($"🛡️ Auditing security of {settings.TargetPath}...");

        var args = new Dictionary<string, object?>
        {
            ["targetPath"] = settings.TargetPath
        };

        var result = await client.CallToolAsync("audit_dependencies", args);
        ToolResponseFormatter.Format(result, "audit_dependencies");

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