using System.Net;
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
/// Command for analyzing code complexity using LMCP MCP tools
/// </summary>
public class ComplexityCommand : AsyncCommand<ComplexityCommandOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, ComplexityCommandOptions settings)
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
                    return await ExecuteComplexityAnalysis(client, settings);

                case "maintainability":
                    return await ExecuteMaintainabilityAnalysis(client, settings);

                case "hotspots":
                    return await ExecuteHotspotAnalysis(client, settings);

                default:
                    AnsiConsole.MarkupLine($"[red]Error: Unknown command '{settings.Command}'. Use: analyze, maintainability, hotspots.[/]");
                    return 1;
            }
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during complexity analysis: {ex.Message}");
            return 1;
        }
    }

    private async Task<int> ExecuteComplexityAnalysis(McpClient client, ComplexityCommandOptions settings)
    {
        AnsiConsole.WriteLine($"🔍 Analyzing complexity in {settings.TargetPath}...");

        var args = new Dictionary<string, object?>
        {
            ["targetPath"] = settings.TargetPath,
            ["threshold"] = settings.Threshold,
            ["includeCognitive"] = settings.IncludeCognitive
        };

        var result = await client.CallToolAsync("analyze_complexity", args);

        ToolResponseFormatter.Format(result, "analyze_complexity");

        return 0;
    }

    private async Task<int> ExecuteMaintainabilityAnalysis(McpClient client, ComplexityCommandOptions settings)
    {
        AnsiConsole.WriteLine($"📊 Analyzing maintainability of {settings.TargetPath}...");

        var args = new Dictionary<string, object?>
        {
            ["targetPath"] = settings.TargetPath,
            ["minIndex"] = settings.MinIndex
        };

        var result = await client.CallToolAsync("measure_maintainability", args);

        ToolResponseFormatter.Format(result, "measure_maintainability");

        return 0;
    }

    private async Task<int> ExecuteHotspotAnalysis(McpClient client, ComplexityCommandOptions settings)
    {
        AnsiConsole.WriteLine($"🔥 Identifying complexity hotspots in {settings.TargetPath}...");

        var args = new Dictionary<string, object?>
        {
            ["targetPath"] = settings.TargetPath,
            ["complexityThreshold"] = settings.Threshold,
            ["maintainabilityThreshold"] = settings.MinIndex,
            ["maxResults"] = settings.MaxResults
        };

        var result = await client.CallToolAsync("identify_hotspots", args);

        ToolResponseFormatter.Format(result, "identify_hotspots");

        return 0;
    }

    private void DisplayComplexityTable(dynamic result)
    {
        string json = System.Text.Json.JsonSerializer.Serialize(result.Content);
        try
        {
            var parsed = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(json);
            if (parsed.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in parsed.EnumerateArray())
                {
                    if (item.TryGetProperty("text", out var textProp))
                    {
                        string text = textProp.GetString() ?? "";
                        if (text.StartsWith("{"))
                        {
                            var analysisResult = System.Text.Json.JsonSerializer.Deserialize<ComplexityAnalysisResult>(text);
                            if (analysisResult != null)
                            {
                                DisplayComplexityAnalysisResult(analysisResult);
                                return;
                            }
                        }
                    }
                }
            }
            // Fallback to default formatting
            ToolResponseFormatter.Format(result, "analyze_complexity");
        }
        catch (Exception)
        {
            // Fallback to default formatting
            ToolResponseFormatter.Format(result, "analyze_complexity");
        }
    }

    private void DisplayComplexityAnalysisResult(ComplexityAnalysisResult result)
    {
        if (!result.Success)
        {
            AnsiConsole.MarkupLine($"[red]✗ Analysis failed: {result.TargetPath}[/]");
            return;
        }

        AnsiConsole.MarkupLine($"[green]✓ Complexity analysis completed[/]");
        AnsiConsole.MarkupLine($"[dim]Target: {result.TargetPath}[/]");
        AnsiConsole.MarkupLine($"[dim]Methods analyzed: {result.Summary.TotalMethods}[/]");
        AnsiConsole.MarkupLine($"[dim]Complex methods: {result.Summary.ComplexMethods}[/]");
        AnsiConsole.MarkupLine($"[dim]Average complexity: {result.Summary.AverageComplexity:F1}[/]");
        AnsiConsole.WriteLine();

        if (result.Methods.Any())
        {
            var table = new Table();
            table.AddColumn("Method");
            table.AddColumn("Line");
            table.AddColumn("Cyclomatic");
            table.AddColumn("Cognitive");
            table.AddColumn("Severity");

            foreach (var method in result.Methods.OrderByDescending(m => Math.Max(m.CyclomaticComplexity, m.CognitiveComplexity)).Take(20))
            {
                var severityColor = method.Severity switch
                {
                    ComplexitySeverity.Critical => "red",
                    ComplexitySeverity.High => "yellow",
                    ComplexitySeverity.Medium => "blue",
                    _ => "green"
                };

                table.AddRow(
                    method.MethodName,
                    method.LineNumber.ToString(),
                    method.CyclomaticComplexity.ToString(),
                    method.CognitiveComplexity.ToString(),
                    $"[{severityColor}]{method.Severity}[/]"
                );
            }

            AnsiConsole.Write(table);
        }

        if (result.Recommendations.Any())
        {
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[yellow]Recommendations:[/]");
            foreach (var rec in result.Recommendations)
            {
                AnsiConsole.MarkupLine($"• [{rec.Priority}]{rec.Action}[/] - {rec.ExpectedBenefit}");
            }
        }

        AnsiConsole.MarkupLine($"\n[dim]Execution time: {result.ExecutionTime.TotalSeconds:F1}s[/]");
    }

    private void DisplayMaintainabilityTable(dynamic result)
    {
        // For now, use default formatting
        ToolResponseFormatter.Format(result, "measure_maintainability");
    }

    private void DisplayHotspotsTable(dynamic result)
    {
        // For now, use default formatting
        ToolResponseFormatter.Format(result, "identify_hotspots");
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