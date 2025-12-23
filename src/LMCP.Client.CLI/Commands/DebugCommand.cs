using System.Net.Sockets;
using System.Text.Json;
using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Services;
using LMCP.Client.CLI.Utilities;
using ModelContextProtocol.Client;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

// Firm Rule: This CLI client ONLY uses MCP SSE protocol for debugging LMCP SSE Server.
// No direct HTTP requests, curl, or external tools allowed - all interactions via SSE.

public class DebugCommand : AsyncCommand<DebugOptions>
{
    private readonly SourceAnalyzer _analyzer = new();

    public override async Task<int> ExecuteAsync(CommandContext context, DebugOptions settings)
    {
        // Check if LMCP server is running on the specified port
        var endpointUri = new Uri(settings.Url);
        if (!IsServerRunning(endpointUri))
        {
            AnsiConsole.WriteLine($"LMCP server is not running on port {endpointUri.Port}.");
            return 1;
        }

        var report = new DebugReport();

        await AnsiConsole.Status()
            .StartAsync("Analyzing MCP Server...", async ctx =>
            {
                // 1. MCP Discovery
                ctx.Status("Connecting to MCP server...");
                try
                {
                    var options = new HttpClientTransportOptions { Endpoint = new Uri(settings.Url) };
                    // Firm rule: ONLY use MCP SSE protocol
                    if (!options.Endpoint.ToString().EndsWith("/sse"))
                        throw new InvalidOperationException("Only MCP SSE protocol is allowed for server connections.");

                    var transport = new HttpClientTransport(options);
                    await using var client = await McpClient.CreateAsync(transport);

                    // Check LMCP health status before using any tool
                    if (!await CheckServerHealthAsync(client))
                    {
                        AnsiConsole.MarkupLine("[red]Aborting due to server health check failure.[/]");
                        return; // Exit the status block
                    }

                    report.ServerInfo = client.ServerInfo;

                    var tools = await client.ListToolsAsync();
                    foreach (var tool in tools) report.McpTools.Add(tool.ProtocolTool);
                    AnsiConsole.MarkupLine("[green]Successfully discovered {0} tools via MCP[/]", tools.Count);
                }
                catch (Exception ex)
                {
                    AnsiConsole.MarkupLine("[red]Error during MCP discovery: {0}[/]", ex.Message);
                    report.Errors.Add($"Discovery error: {ex.Message}");
                }

                // 2. Source Analysis
                ctx.Status("Analyzing source code...");
                try
                {
                    var sourcePath = Path.GetFullPath(settings.SourcePath);
                    if (Directory.Exists(sourcePath))
                    {
                        var sourceTools = _analyzer.AnalyzeDirectory(sourcePath);
                        report.SourceTools = sourceTools;
                        AnsiConsole.MarkupLine("[green]Successfully analyzed {0} tools from source[/]",
                            sourceTools.Count);
                    }
                    else
                    {
                        AnsiConsole.MarkupLine("[yellow]Source path not found: {0}[/]", sourcePath);
                        report.Errors.Add($"Source path not found: {sourcePath}");
                    }
                }
                catch (Exception ex)
                {
                    AnsiConsole.MarkupLine("[red]Error during source analysis: {0}[/]", ex.Message);
                    report.Errors.Add($"Source analysis error: {ex.Message}");
                }

                // 3. Comparison
                ctx.Status("Comparing metadata...");
                CompareMetadata(report);

                // 4. Testing (Optional)
            });

        // 4. Testing (Optional)
        if (settings.RunTests) await RunToolTests(report, settings.Url);

        // 5. Output
        var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });

        if (!string.IsNullOrEmpty(settings.OutputFile))
        {
            await File.WriteAllTextAsync(settings.OutputFile, json);
            AnsiConsole.MarkupLine("[green]Debug report saved to {0}[/]", settings.OutputFile);
        }
        else
        {
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[bold blue]Debug Report JSON:[/]");
            AnsiConsole.WriteLine(json);
        }

        return 0;
    }

    private async Task RunToolTests(DebugReport report, string url)
    {
        try
        {
            var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(url) });
            await using var client = await McpClient.CreateAsync(transport);

            // Test 'echo' tool
            await TestTool(client, report, "echo", new Dictionary<string, object?> { ["message"] = "Debug Test" });

            // Test 'add_memory' tool
            await TestTool(client, report, "add_memory", new Dictionary<string, object?>
            {
                ["content"] = "Test memory from CLI debug tool",
                ["importance"] = 5,
                ["tags"] = new[] { "test", "cli", "debug" }
            });

            // Test 'search_memories' tool
            await TestTool(client, report, "search_memories", new Dictionary<string, object?>
            {
                ["query"] = "test memory"
            });

            // Test 'list_memories' tool
            await TestTool(client, report, "list_memories", new Dictionary<string, object?>
            {
                ["limit"] = 5
            });

            // Test 'get_memory_stats' tool (no params)
            await TestTool(client, report, "get_memory_stats", null);

            // Test 'check_brackets' tool
            var bracesTestFile = TestDataManager.FindTestFile("brackets", "test_braces.cs");
            if (!string.IsNullOrEmpty(bracesTestFile) && File.Exists(bracesTestFile))
            {
                var content = await File.ReadAllTextAsync(bracesTestFile);
                await TestTool(client, report, "check_brackets",
                    new Dictionary<string, object?> { ["content"] = content, ["language"] = "cs" });
            }
            else
            {
                report.Errors.Add("Test file 'brackets/test_braces.cs' not found for bracket checking test");
            }

            AnsiConsole.WriteLine("Tool testing completed.");
        }
        catch (Exception ex)
        {
            report.Errors.Add($"Testing error: {ex.Message}");
        }
    }

    private async Task TestTool(McpClient client, DebugReport report, string toolName,
        Dictionary<string, object?>? args)
    {
        if (!report.McpTools.Any(t => t.Name == toolName))
        {
            AnsiConsole.MarkupLine("[yellow]Tool '{0}' not found, skipping test.[/]", toolName);
            return;
        }

        try
        {
            AnsiConsole.WriteLine($"Testing '{toolName}' tool...");
            var result = await client.CallToolAsync(toolName, args);
            var output = JsonSerializer.Serialize(result.Content);
            report.TestResults.Add(new TestResult { ToolName = toolName, Success = true, Output = output });
            AnsiConsole.WriteLine($"✓ {toolName} test successful.");
            ToolResponseFormatter.Format(result, toolName);
        }
        catch (Exception ex)
        {
            report.TestResults.Add(new TestResult { ToolName = toolName, Success = false, Error = ex.Message });
            AnsiConsole.WriteLine($"✗ {toolName} test failed: {ex.Message}");
            // Note: In failure, result may not be available, so skip formatter
        }
    }

    private void CompareMetadata(DebugReport report)
    {
        foreach (var mcpTool in report.McpTools)
        {
            var match = report.SourceTools.FirstOrDefault(t =>
                t.MethodName.Equals(mcpTool.Name, StringComparison.OrdinalIgnoreCase) ||
                t.MethodName.Replace("Async", "").Equals(mcpTool.Name, StringComparison.OrdinalIgnoreCase));

            if (match == null)
            {
                report.ComparisonIssues.Add($"Tool '{mcpTool.Name}' found in MCP but not in source code.");
            }
            else
            {
                // Description check
                if (!string.IsNullOrEmpty(match.Description) && !match.Description.Equals(mcpTool.Description))
                    report.ComparisonIssues.Add(
                        $"Description mismatch for '{mcpTool.Name}': MCP says '{mcpTool.Description}', Source says '{match.Description}'");

                // Parameter count check (InputSchema contains the parameters)
                var mcpParamCount = 0;
                if (mcpTool.InputSchema.ValueKind == JsonValueKind.Object)
                    if (mcpTool.InputSchema.TryGetProperty("properties", out var props) &&
                        props.ValueKind == JsonValueKind.Object)
                        mcpParamCount = props.EnumerateObject().Count();

                var sourceParamCount = match.Parameters.Count;
                if (mcpParamCount != sourceParamCount)
                    report.ComparisonIssues.Add(
                        $"Parameter count mismatch for '{mcpTool.Name}': MCP has {mcpParamCount}, Source has {sourceParamCount}");
                else if (mcpParamCount > 0)
                    report.ComparisonIssues.Add($"✓ Tool '{mcpTool.Name}' matches: {sourceParamCount} parameters");
            }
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
            return true;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine("[red]LMCP server health check failed (via SSE): {0}[/]", ex.Message);
            return false;
        }
    }
}