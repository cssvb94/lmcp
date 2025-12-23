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
/// Command for architecture compliance analysis using LMCP MCP tools
/// </summary>
public class ArchitectureComplianceCommand : AsyncCommand<ArchitectureComplianceCliOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, ArchitectureComplianceCliOptions settings)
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
                case "check":
                    return await ExecuteComplianceCheck(client, settings);

                case "analyze":
                    return await ExecuteArchitectureAnalysis(client, settings);

                case "report":
                    return await ExecuteReportGeneration(client, settings);

                default:
                    AnsiConsole.MarkupLine($"[red]Error: Unknown command '{settings.Command}'. Use: check, analyze, report.[/]");
                    return 1;
            }
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during architecture compliance: {ex.Message}");
            return 1;
        }
    }

    private async Task<int> ExecuteComplianceCheck(McpClient client, ArchitectureComplianceCliOptions settings)
    {
        AnsiConsole.WriteLine($"🔍 Checking architecture compliance in {settings.TargetPath}...");

        var includePatterns = ParsePatterns(settings.IncludePatterns) ?? new List<string> { "*.cs" };
        // Prepend target path to patterns
        if (Directory.Exists(settings.TargetPath) && !settings.TargetPath.EndsWith("/"))
            settings.TargetPath += "/";
        if (Directory.Exists(settings.TargetPath))
        {
            includePatterns = includePatterns.Select(p => settings.TargetPath + p).ToList();
        }

        var enabledRules = ParseRules(settings.Rules) ?? Enum.GetValues<ArchitectureRule>().ToList();

        var complianceOptions = new ArchitectureComplianceOptions
        {
            IncludePatterns = includePatterns,
            ExcludePatterns = ParsePatterns(settings.ExcludePatterns) ?? new List<string> { "*/bin/*", "*/obj/*", "*/Test*" },
            EnabledRules = enabledRules,
            IncludeDependencyAnalysis = true,
            MaxViolationsPerFile = 20
        };

        var args = new Dictionary<string, object?>
        {
            ["options"] = complianceOptions
        };

        var result = await client.CallToolAsync("check_compliance", args);
        ToolResponseFormatter.Format(result, "check_compliance");

        return 0;
    }

    private async Task<int> ExecuteArchitectureAnalysis(McpClient client, ArchitectureComplianceCliOptions settings)
    {
        AnsiConsole.WriteLine($"🔍 Analyzing architecture in {settings.TargetPath}...");

        var analysisOptions = new ArchitectureAnalysisOptions
        {
            TargetPath = settings.TargetPath,
            FocusRules = ParseRules(settings.Rules) ?? new List<ArchitectureRule>(),
            GenerateDependencyGraph = settings.GenerateGraph ?? false,
            OutputFormat = "summary"
        };

        var args = new Dictionary<string, object?>
        {
            ["options"] = analysisOptions
        };

        var result = await client.CallToolAsync("analyze_architecture", args);
        ToolResponseFormatter.Format(result, "analyze_architecture");

        return 0;
    }

    private async Task<int> ExecuteReportGeneration(McpClient client, ArchitectureComplianceCliOptions settings)
    {
        AnsiConsole.WriteLine($"📋 Generating architecture report for {settings.TargetPath}...");

        var reportOptions = new ArchitectureReportOptions
        {
            TargetPath = settings.TargetPath,
            Format = settings.ReportFormat ?? "json",
            IncludeDependencyGraph = false,
            MinSeverity = new List<ArchitectureSeverity> { ArchitectureSeverity.Low }
        };

        var args = new Dictionary<string, object?>
        {
            ["options"] = reportOptions
        };

        var result = await client.CallToolAsync("generate_architecture_report", args);
        ToolResponseFormatter.Format(result, "generate_architecture_report");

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

    private static List<ArchitectureRule>? ParseRules(string? rules)
    {
        if (string.IsNullOrEmpty(rules))
            return null;

        var result = new List<ArchitectureRule>();
        foreach (var rule in rules.Split(','))
        {
            if (Enum.TryParse<ArchitectureRule>(rule.Trim(), out var parsedRule))
            {
                result.Add(parsedRule);
            }
        }
        return result;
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