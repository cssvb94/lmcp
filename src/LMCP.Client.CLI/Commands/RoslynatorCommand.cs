using System.Net.Sockets;
using System.Text.Json;
using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Utilities;
using LMCP.Core.Models.Roslynator;
using ModelContextProtocol.Client;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

/// <summary>
///     Command for testing Roslynator code analysis tools
/// </summary>
public class RoslynatorCommand : AsyncCommand<RoslynatorOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, RoslynatorOptions settings)
    {
        try
        {
            if (string.IsNullOrEmpty(settings.Target))
            {
                AnsiConsole.MarkupLine("[red]Error: --target is required and cannot be empty.[/]");
                AnsiConsole.MarkupLine("[blue]Usage examples:[/]");
                AnsiConsole.MarkupLine("  lmcp-client roslynator --tool analyze --target MyProject.csproj");
                AnsiConsole.MarkupLine("  lmcp-client roslynator --tool fix --target MySolution.sln");
                return 1;
            }

            // Resolve the target path - if it's relative, make it relative to the project root
            var resolvedTarget = ResolveTargetPath(settings.Target);
            if (string.IsNullOrEmpty(resolvedTarget))
            {
                AnsiConsole.MarkupLine(
                    $"[red]Error: Target path '{settings.Target}' could not be resolved or does not exist.[/]");
                return 1;
            }

            settings.Target = resolvedTarget;

            var options = new HttpClientTransportOptions { Endpoint = new Uri("http://localhost:5000/sse") };
            // Firm rule: ONLY use MCP SSE protocol
            if (!options.Endpoint.ToString().EndsWith("/sse"))
                throw new InvalidOperationException("Only MCP SSE protocol is allowed for server connections.");

            // Check if LMCP server is running on port 5000
            if (!IsServerRunning(options.Endpoint))
            {
                AnsiConsole.WriteLine("LMCP server is not running on port 5000.");
                return 1;
            }

            var transport = new HttpClientTransport(options);
            await using var client = await McpClient.CreateAsync(transport);

            // Check LMCP health status before using any tool
            if (!await CheckServerHealthAsync(client)) return 1;

            var progress = AnsiConsole.Progress()
                .AutoRefresh(true)
                .AutoClear(false)
                .Columns(new TaskDescriptionColumn(), new ProgressBarColumn(), new PercentageColumn(),
                    new RemainingTimeColumn(), new SpinnerColumn());

            await progress.StartAsync(async ctx =>
            {
                var task = ctx.AddTask($"Running {settings.Tool} on {Path.GetFileName(settings.Target)}");
                task.MaxValue = 100;

                task.Value = 10;
                var toolName = settings.Tool.ToLower() switch
                {
                    "analyze" => "analyze_code",
                    "fix" => "fix_code",
                    "symbols" => "list_symbols",
                    "find" => "find_symbol",
                    "format" => "format_code",
                    "spell" => "spell_check",
                    "lines" => "count_lines",
                    "stats" => "get_workspace_stats",
                    "cache" => "clear_workspace_cache",
                    _ => settings.Tool
                };
                var args = new Dictionary<string, object?>
                {
                    ["targetPath"] = settings.Target
                };

                // Add tool-specific arguments (only pass supported Roslynator CLI options)
                switch (settings.Tool.ToLower())
                {
                    case "analyze":
                        // Roslynator analyze doesn't support severity filter in CLI
                        // Severity filtering is done on the results after analysis
                        args["analyzers"] = settings.GetAnalyzersArray();
                        break;
                    case "fix":
                        args["diagnostics"] = settings.GetDiagnosticsArray();
                        args["analyzers"] = settings.GetAnalyzersArray();
                        break;
                    case "symbols":
                        args["symbolKind"] = settings.SymbolKind;
                        args["visibility"] = settings.Visibility;
                        args["depth"] = settings.Depth;
                        break;
                    case "find":
                        args["symbolName"] = settings.SymbolName;
                        args["symbolKind"] = settings.SymbolKind;
                        break;
                    case "spell":
                        args["scope"] = settings.GetScopeArray();
                        break;
                    case "lines":
                        args["logicalLines"] = settings.LogicalLines;
                        break;
                }

                if (!string.IsNullOrEmpty(settings.OptionsJson)) args["optionsJson"] = settings.OptionsJson;

                AnsiConsole.WriteLine($"🔧 Calling {toolName} tool on {settings.Target}...");
                var result = await client.CallToolAsync(toolName, args);
                task.Value = 90;

                // Handle result formatting with filtering for analyze tool
                if (toolName == "analyze_code")
                    DisplayAnalysisResults(result, settings);
                else
                    ToolResponseFormatter.Format(result, toolName);
                task.Value = 100;
            });

            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during Roslynator tool execution: {ex.Message}");
            return 1;
        }
    }


    private string ResolveTargetPath(string targetPath)
    {
        // If it's an absolute path and exists, use it
        if (Path.IsPathRooted(targetPath) && (File.Exists(targetPath) || Directory.Exists(targetPath)))
            return targetPath;

        // Try relative to current directory
        var currentDirPath = Path.Combine(Directory.GetCurrentDirectory(), targetPath);
        if (File.Exists(currentDirPath) || Directory.Exists(currentDirPath)) return currentDirPath;

        // Try to find the project root by looking for .sln files
        var projectRoot = FindProjectRoot();
        if (!string.IsNullOrEmpty(projectRoot))
        {
            var rootRelativePath = Path.Combine(projectRoot, targetPath);
            if (File.Exists(rootRelativePath) || Directory.Exists(rootRelativePath)) return rootRelativePath;
        }

        return null; // Could not resolve
    }

    private string FindProjectRoot()
    {
        var currentDir = Directory.GetCurrentDirectory();
        var directory = new DirectoryInfo(currentDir);

        // Walk up the directory tree looking for .sln files
        while (directory != null)
        {
            if (directory.GetFiles("*.sln").Any()) return directory.FullName;
            directory = directory.Parent;
        }

        return null;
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

    private static void DisplayAnalysisResults(dynamic result, RoslynatorOptions settings)
    {
        string json = JsonSerializer.Serialize(result.Content);
        try
        {
            var parsed = JsonSerializer.Deserialize<JsonElement>(json);
            if (parsed.ValueKind == JsonValueKind.Array)
                foreach (var item in parsed.EnumerateArray())
                    if (item.TryGetProperty("text", out var textProp))
                    {
                        var text = textProp.GetString() ?? "";
                        if (text.StartsWith("{"))
                        {
                            var analysisResult = JsonSerializer.Deserialize<RoslynatorAnalysisResult>(text);
                            if (analysisResult != null)
                            {
                                DisplayFilteredAnalysisResult(analysisResult, settings);
                                return;
                            }
                        }
                    }

            // Fallback to default formatting
            ToolResponseFormatter.Format(result, "analyze_code");
        }
        catch (Exception)
        {
            // Fallback to default formatting
            ToolResponseFormatter.Format(result, "analyze_code");
        }
    }

    private static void DisplayFilteredAnalysisResult(RoslynatorAnalysisResult result, RoslynatorOptions settings)
    {
        if (!result.Success)
        {
            AnsiConsole.MarkupLine($"[red]✗ Analysis failed: {result.ErrorMessage}[/]");
            return;
        }

        // Filter diagnostics based on settings.Filter
        var filteredDiagnostics = FilterDiagnostics(result.Diagnostics, settings.Filter);

        AnsiConsole.MarkupLine($"[green]✓ Analysis completed - Found {filteredDiagnostics.Count} diagnostics[/]");

        if (filteredDiagnostics.Count > 0) DisplayDiagnosticsTable(filteredDiagnostics, settings.Limit);

        // Show execution time
        AnsiConsole.MarkupLine($"\n[dim]Execution time: {result.ExecutionTime.TotalSeconds:F1}s[/]");
        AnsiConsole.MarkupLine($"[dim]Target: {result.TargetPath}[/]");
    }

    private static List<RoslynatorDiagnostic> FilterDiagnostics(List<RoslynatorDiagnostic> diagnostics, string filter)
    {
        if (filter.Equals("all", StringComparison.OrdinalIgnoreCase)) return diagnostics;

        var severityOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["hidden"] = 0,
            ["info"] = 1,
            ["warning"] = 2,
            ["error"] = 3
        };

        // Map filter to minimum severity level
        var minSeverityLevel = filter.ToLower() switch
        {
            "error" => severityOrder["error"],
            "warning" => severityOrder["warning"],
            "info" => severityOrder["info"],
            "hidden" => severityOrder["hidden"],
            _ => 0 // Default to show all
        };

        return diagnostics.Where(d =>
        {
            if (string.IsNullOrEmpty(d.Severity)) return true;
            return severityOrder.TryGetValue(d.Severity, out var diagSeverityLevel) &&
                   diagSeverityLevel >= minSeverityLevel;
        }).ToList();
    }

    private static void DisplayDiagnosticsTable(List<RoslynatorDiagnostic> diagnostics, int limit)
    {
        var displayCount = Math.Min(limit, diagnostics.Count);

        var table = new Table();
        table.AddColumn("File");
        table.AddColumn("Line");
        table.AddColumn("Severity");
        table.AddColumn("Id");
        table.AddColumn("Message");

        for (var i = 0; i < displayCount; i++)
        {
            var diag = diagnostics[i];
            var severityColor = diag.Severity.ToLower() switch
            {
                "error" => "red",
                "warning" => "yellow",
                "info" => "blue",
                "hidden" => "gray",
                _ => "white"
            };

            var truncatedMessage = diag.Message.Length > 60 ? diag.Message.Substring(0, 57) + "..." : diag.Message;

            table.AddRow(
                Path.GetFileName(diag.FilePath),
                diag.LineNumber.ToString(),
                $"[{severityColor}]{diag.Severity}[/]",
                diag.Id,
                truncatedMessage
            );
        }

        AnsiConsole.Write(table);

        // Show summary of remaining diagnostics
        if (diagnostics.Count > displayCount)
        {
            var remaining = diagnostics.Skip(displayCount);
            var severityGroups = remaining
                .GroupBy(d => d.Severity)
                .ToDictionary(g => g.Key, g => g.Count());

            AnsiConsole.MarkupLine($"\n[yellow]... and {diagnostics.Count - displayCount} more diagnostics:[/]");

            foreach (var group in severityGroups.OrderBy(g => g.Key))
            {
                var sevColor = group.Key.ToLower() switch
                {
                    "error" => "red",
                    "warning" => "yellow",
                    "info" => "blue",
                    "hidden" => "gray",
                    _ => "white"
                };
                AnsiConsole.MarkupLine($"  [{sevColor}]• {group.Value} {group.Key.ToLower()} diagnostics[/]");
            }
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