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
/// Command for performance profiling and analysis using LMCP MCP tools
/// </summary>
public class PerformanceProfilingCommand : AsyncCommand<PerformanceProfilingOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, PerformanceProfilingOptions settings)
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
                case "profile":
                    return await ExecutePerformanceProfiling(client, settings);

                case "analyze":
                    return await ExecutePatternsAnalysis(client, settings);

                case "hotspots":
                    return await ExecuteHotspotAnalysis(client, settings);

                case "report":
                    return await ExecuteReportGeneration(client, settings);

                default:
                    AnsiConsole.MarkupLine($"[red]Error: Unknown command '{settings.Command}'. Use: profile, analyze, hotspots, report.[/]");
                    return 1;
            }
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during performance profiling: {ex.Message}");
            return 1;
        }
    }

    private async Task<int> ExecutePerformanceProfiling(McpClient client, PerformanceProfilingOptions settings)
    {
        AnsiConsole.WriteLine($"🔍 Profiling performance in {settings.TargetPath}...");

        var includePatterns = ParsePatterns(settings.IncludePatterns) ?? new List<string> { "*.cs" };
        // Prepend target path to patterns
        if (Directory.Exists(settings.TargetPath) && !settings.TargetPath.EndsWith("/"))
            settings.TargetPath += "/";
        if (Directory.Exists(settings.TargetPath))
        {
            includePatterns = includePatterns.Select(p => settings.TargetPath + p).ToList();
        }

        var enabledRules = ParseRules(settings.Rules) ?? Enum.GetValues<PerformanceRule>().ToList();

        var profileOptions = new ProfilePerformanceOptions
        {
            IncludePatterns = includePatterns,
            ExcludePatterns = ParsePatterns(settings.ExcludePatterns) ?? new List<string> { "*/bin/*", "*/obj/*", "*/Test*" },
            EnabledRules = enabledRules,
            IncludeAsyncAnalysis = true,
            IncludeMemoryAnalysis = true,
            MaxIssuesPerFile = 50
        };

        var args = new Dictionary<string, object?>
        {
            ["options"] = profileOptions
        };

        var result = await client.CallToolAsync("profile_performance", args);
        ToolResponseFormatter.Format(result, "profile_performance");

        return 0;
    }

    private async Task<int> ExecuteHotspotAnalysis(McpClient client, PerformanceProfilingOptions settings)
    {
        AnsiConsole.WriteLine($"🔍 Analyzing performance hotspots in {settings.TargetPath}...");

        var analyzeOptions = new AnalyzeHotspotsOptions
        {
            TargetPath = settings.TargetPath,
            TopCount = settings.TopCount ?? 10,
            FocusRules = ParseRules(settings.Rules) ?? new List<PerformanceRule>(),
            IncludeFileMetrics = true
        };

        var args = new Dictionary<string, object?>
        {
            ["options"] = analyzeOptions
        };

        var result = await client.CallToolAsync("analyze_hotspots", args);
        ToolResponseFormatter.Format(result, "analyze_hotspots");

        return 0;
    }

    private async Task<int> ExecutePatternsAnalysis(McpClient client, PerformanceProfilingOptions settings)
    {
        AnsiConsole.WriteLine($"🔍 Analyzing patterns for {settings.TargetPath}...");

        var analyzeOptions = new PerformanceAnalyzePatternsOptions
        {
            TargetPath = settings.TargetPath,
            CustomPatterns = new List<string>(),
            UseBuiltInPatterns = true,
            FocusRules = ParseRules(settings.Rules) ?? new List<PerformanceRule>()
        };

        var args = new Dictionary<string, object?>
        {
            ["options"] = analyzeOptions
        };

        var result = await client.CallToolAsync("analyze_patterns", args);
        ToolResponseFormatter.Format(result, "analyze_patterns");

        return 0;
    }

    private async Task<int> ExecuteReportGeneration(McpClient client, PerformanceProfilingOptions settings)
    {
        AnsiConsole.WriteLine($"📋 Generating performance report for {settings.TargetPath}...");

        var reportOptions = new GeneratePerformanceReportOptions
        {
            TargetPath = settings.TargetPath,
            Format = settings.ReportFormat ?? "json",
            IncludeCodeSnippets = true,
            MinSeverity = new List<PerformanceSeverity> { PerformanceSeverity.Low }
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

    private static List<PerformanceRule>? ParseRules(string? rules)
    {
        if (string.IsNullOrEmpty(rules))
            return null;

        var result = new List<PerformanceRule>();
        foreach (var rule in rules.Split(','))
        {
            if (Enum.TryParse<PerformanceRule>(rule.Trim(), out var parsedRule))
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