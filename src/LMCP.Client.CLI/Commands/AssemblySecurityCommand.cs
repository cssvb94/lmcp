using System.Net;
using System.Net.Sockets;
using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Utilities;
using ModelContextProtocol.Client;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

/// <summary>
/// Command for .NET assembly security analysis using LMCP MCP tools
/// </summary>
public class AssemblySecurityCommand : AsyncCommand<AssemblySecurityOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, AssemblySecurityOptions settings)
    {
        try
        {
            if (string.IsNullOrEmpty(settings.Command) || string.IsNullOrEmpty(settings.AssemblyPath))
            {
                AnsiConsole.MarkupLine("[red]Error: Command and assembly path are required.[/]");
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
                case "analyze":
                    return await ExecuteAssemblyAnalysis(client, settings);

                case "hardening":
                    return await ExecuteHardeningCheck(client, settings);

                case "manifest":
                    return await ExecuteManifestAudit(client, settings);

                default:
                    AnsiConsole.MarkupLine($"[red]Error: Unknown command '{settings.Command}'. Use: analyze, hardening, manifest.[/]");
                    return 1;
            }
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during assembly security analysis: {ex.Message}");
            return 1;
        }
    }

    private async Task<int> ExecuteAssemblyAnalysis(McpClient client, AssemblySecurityOptions settings)
    {
        AnsiConsole.WriteLine($"🔍 Analyzing security of {settings.AssemblyPath}...");

        var args = new Dictionary<string, object?>
        {
            ["assemblyPath"] = settings.AssemblyPath
        };

        var result = await client.CallToolAsync("analyze_assembly", args);
        ToolResponseFormatter.Format(result, "analyze_assembly");

        return 0;
    }

    private async Task<int> ExecuteHardeningCheck(McpClient client, AssemblySecurityOptions settings)
    {
        AnsiConsole.WriteLine($"🛡️ Checking hardening of {settings.AssemblyPath}...");

        var args = new Dictionary<string, object?>
        {
            ["assemblyPath"] = settings.AssemblyPath
        };

        var result = await client.CallToolAsync("check_hardening", args);
        ToolResponseFormatter.Format(result, "check_hardening");

        return 0;
    }

    private async Task<int> ExecuteManifestAudit(McpClient client, AssemblySecurityOptions settings)
    {
        AnsiConsole.WriteLine($"📋 Auditing manifest of {settings.AssemblyPath}...");

        var args = new Dictionary<string, object?>
        {
            ["assemblyPath"] = settings.AssemblyPath
        };

        var result = await client.CallToolAsync("audit_manifest", args);
        ToolResponseFormatter.Format(result, "audit_manifest");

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