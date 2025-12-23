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
/// Command for OWASP security analysis using LMCP MCP tools
/// </summary>
public class OwaspSecurityCommand : AsyncCommand<OwaspSecurityCliOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, OwaspSecurityCliOptions settings)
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
                case "analyze":
                    return await ExecuteSecurityAnalysis(client, settings);

                case "deep-analyze":
                    return await ExecuteDeepAnalysis(client, settings);

                case "report":
                    return await ExecuteReportGeneration(client, settings);

                default:
                    AnsiConsole.MarkupLine($"[red]Error: Unknown command '{settings.Command}'. Use: analyze, deep-analyze, report.[/]");
                    return 1;
            }
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during OWASP security analysis: {ex.Message}");
            return 1;
        }
    }

    private async Task<int> ExecuteSecurityAnalysis(McpClient client, OwaspSecurityCliOptions settings)
    {
        AnsiConsole.WriteLine($"🔒 Analyzing OWASP security in {settings.TargetPath}...");

        var includePatterns = ParsePatterns(settings.IncludePatterns) ?? new List<string> { "*.cs" };
        // Prepend target path to patterns
        if (Directory.Exists(settings.TargetPath) && !settings.TargetPath.EndsWith("/"))
            settings.TargetPath += "/";
        if (Directory.Exists(settings.TargetPath))
        {
            includePatterns = includePatterns.Select(p => settings.TargetPath + p).ToList();
        }

        var enabledRules = ParseRules(settings.Rules) ?? Enum.GetValues<OwaspVulnerability>().ToList();

        var securityOptions = new OwaspSecurityOptions
        {
            IncludePatterns = includePatterns,
            ExcludePatterns = ParsePatterns(settings.ExcludePatterns) ?? new List<string> { "*/bin/*", "*/obj/*", "*/Test*" },
            EnabledVulnerabilities = enabledRules,
            IncludeDataFlowAnalysis = true,
            IncludeTaintAnalysis = true,
            MaxVulnerabilitiesPerFile = 25
        };

        var args = new Dictionary<string, object?>
        {
            ["options"] = securityOptions
        };

        var result = await client.CallToolAsync("analyze_security", args);
        ToolResponseFormatter.Format(result, "analyze_security");

        return 0;
    }

    private async Task<int> ExecuteDeepAnalysis(McpClient client, OwaspSecurityCliOptions settings)
    {
        AnsiConsole.WriteLine($"🔬 Performing deep OWASP analysis in {settings.TargetPath}...");

        var analysisOptions = new OwaspAnalysisOptions
        {
            TargetPath = settings.TargetPath,
            FocusVulnerabilities = ParseRules(settings.Rules) ?? new List<OwaspVulnerability>(),
            EnableDeepAnalysis = settings.DeepAnalysis ?? false,
            EntryPoints = new List<string>(),
            CustomRiskLevels = new Dictionary<string, RiskLevel>()
        };

        var args = new Dictionary<string, object?>
        {
            ["options"] = analysisOptions
        };

        var result = await client.CallToolAsync("perform_deep_analysis", args);
        ToolResponseFormatter.Format(result, "perform_deep_analysis");

        return 0;
    }

    private async Task<int> ExecuteReportGeneration(McpClient client, OwaspSecurityCliOptions settings)
    {
        AnsiConsole.WriteLine($"📋 Generating OWASP security report for {settings.TargetPath}...");

        var reportOptions = new OwaspReportOptions
        {
            TargetPath = settings.TargetPath,
            Format = settings.ReportFormat ?? "json",
            IncludeCodeSnippets = true,
            MinSeverity = new List<OwaspSeverity> { OwaspSeverity.Info }
        };

        var args = new Dictionary<string, object?>
        {
            ["options"] = reportOptions
        };

        var result = await client.CallToolAsync("generate_security_report", args);
        ToolResponseFormatter.Format(result, "generate_security_report");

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

    private static List<OwaspVulnerability>? ParseRules(string? rules)
    {
        if (string.IsNullOrEmpty(rules))
            return null;

        var result = new List<OwaspVulnerability>();
        foreach (var rule in rules.Split(','))
        {
            if (Enum.TryParse<OwaspVulnerability>(rule.Trim(), out var parsedRule))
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