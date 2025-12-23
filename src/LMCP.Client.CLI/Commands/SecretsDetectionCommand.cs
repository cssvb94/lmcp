using System.Net;
using System.Net.Sockets;
using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Utilities;
using LMCP.Core.Models.Roslynator;
using ModelContextProtocol.Client;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

/// <summary>
/// Command for secrets detection and analysis using LMCP MCP tools
/// </summary>
public class SecretsDetectionCommand : AsyncCommand<SecretsDetectionOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, SecretsDetectionOptions settings)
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
                    return await ExecuteSecretsScan(client, settings);

                case "analyze":
                    return await ExecutePatternsAnalysis(client, settings);

                case "report":
                    return await ExecuteReportGeneration(client, settings);

                default:
                    AnsiConsole.MarkupLine($"[red]Error: Unknown command '{settings.Command}'. Use: scan, analyze, report.[/]");
                    return 1;
            }
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during secrets detection: {ex.Message}");
            return 1;
        }
    }

    private async Task<int> ExecuteSecretsScan(McpClient client, SecretsDetectionOptions settings)
    {
        AnsiConsole.WriteLine($"🔍 Scanning for secrets in {settings.TargetPath}...");

        var defaultPatterns = new List<string> { "*.cs", "*.js", "*.ts", "*.json", "*.xml", "*.config", "*.env" };
        var includePatterns = ParsePatterns(settings.IncludePatterns) ?? defaultPatterns;

        // If target path is a directory, prepend it to patterns
        if (Directory.Exists(settings.TargetPath) && !settings.TargetPath.EndsWith("/"))
            settings.TargetPath += "/";
        if (Directory.Exists(settings.TargetPath))
        {
            includePatterns = includePatterns.Select(p => settings.TargetPath + p).ToList();
        }

        var scanOptions = new ScanSecretsOptions
        {
            IncludePatterns = includePatterns,
            ExcludePatterns = ParsePatterns(settings.ExcludePatterns) ?? new List<string> { "*/bin/*", "*/obj/*", "*/node_modules/*" },
            SecretTypes = Enum.GetValues<SecretType>().ToList(),
            IncludeEntropyCheck = true,
            MinEntropyThreshold = settings.EntropyThreshold ?? 3.5
        };

        var args = new Dictionary<string, object?>
        {
            ["options"] = scanOptions
        };

        var result = await client.CallToolAsync("scan_secrets", args);
        ToolResponseFormatter.Format(result, "scan_secrets");

        return 0;
    }

    private async Task<int> ExecutePatternsAnalysis(McpClient client, SecretsDetectionOptions settings)
    {
        AnsiConsole.WriteLine($"🔍 Analyzing patterns for {settings.TargetPath}...");

        var analyzeOptions = new AnalyzePatternsOptions
        {
            TargetPath = settings.TargetPath,
            CustomPatterns = new List<string>(), // Could add from settings if needed
            UseBuiltInPatterns = true,
            FocusTypes = new List<SecretType>() // All types
        };

        var args = new Dictionary<string, object?>
        {
            ["options"] = analyzeOptions
        };

        var result = await client.CallToolAsync("analyze_patterns", args);
        ToolResponseFormatter.Format(result, "analyze_patterns");

        return 0;
    }

    private async Task<int> ExecuteReportGeneration(McpClient client, SecretsDetectionOptions settings)
    {
        AnsiConsole.WriteLine($"📋 Generating secrets report for {settings.TargetPath}...");

        var reportOptions = new GenerateReportOptions
        {
            TargetPath = settings.TargetPath,
            Format = settings.ReportFormat ?? "json",
            IncludeMaskedValues = false,
            MinSeverity = new List<SecretSeverity> { SecretSeverity.Low }
        };

        var args = new Dictionary<string, object?>
        {
            ["options"] = reportOptions
        };

        var result = await client.CallToolAsync("generate_report", args);
        ToolResponseFormatter.Format(result, "generate_report");

        return 0;
    }

    private static List<string>? ParsePatterns(string? patterns)
    {
        if (string.IsNullOrEmpty(patterns))
            return null;

        return patterns.Split(',')
            .Select(p => p.Trim())
            .Where(p => !string.IsNullOrEmpty(p))
            .ToList();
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