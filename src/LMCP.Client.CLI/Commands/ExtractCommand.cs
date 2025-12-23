using System.Net.Sockets;
using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Utilities;
using ModelContextProtocol.Client;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

// Firm Rule: This CLI client ONLY uses MCP SSE protocol for debugging LMCP SSE Server.
// No direct HTTP requests, curl, or external tools allowed - all interactions via SSE.

public class ExtractCommand : AsyncCommand<ExtractOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, ExtractOptions settings)
    {
        if (!string.IsNullOrEmpty(settings.TestTool))
            // Test mode: run the specified tool on the source file
            return await TestToolOnFile(settings);

        if (settings.TestEmbedding)
            // Test embedding service via MCP
            return await TestEmbeddingService(settings);

        if (settings.TestJetBrains)
            // Test JetBrains tools via MCP
            return await TestJetBrainsTools(settings);

        if (settings.TestTextAnalysis)
            // Test text analysis tools via MCP
            return await TestTextAnalysisTools(settings);

        if (string.IsNullOrEmpty(settings.SourcePath) || string.IsNullOrEmpty(settings.ClassName) ||
            string.IsNullOrEmpty(settings.DestinationDir))
        {
            AnsiConsole.WriteLine("Error: --source, --class, and --dest are required for extraction.");
            return 1;
        }

        try
        {
            var options = new HttpClientTransportOptions { Endpoint = new Uri("http://localhost:5000/sse") };

            // Check if LMCP server is running on port 5000
            if (!IsServerRunning(options.Endpoint))
            {
                AnsiConsole.WriteLine("LMCP server is not running on port 5000.");
                return 1;
            }

            // Firm rule: ONLY use MCP SSE protocol
            if (!options.Endpoint.ToString().EndsWith("/sse"))
                throw new InvalidOperationException("Only MCP SSE protocol is allowed for server connections.");

            var transport = new HttpClientTransport(options);
            await using var client = await McpClient.CreateAsync(transport);

            // Check LMCP health status before using any tool
            if (!await CheckServerHealthAsync(client)) return 1;

            var args = new Dictionary<string, object?>
            {
                ["sourcePath"] = Path.GetFullPath(settings.SourcePath),
                ["className"] = settings.ClassName,
                ["destinationDir"] = Path.GetFullPath(settings.DestinationDir),
                ["removeFromOriginal"] = settings.RemoveFromOriginal
            };

            AnsiConsole.WriteLine($"Testing extraction of {settings.ClassName} from {settings.SourcePath}...");
            var result = await client.CallToolAsync("extract_class_to_file", args);
            AnsiConsole.WriteLine($"Extraction result: {result.Content}");
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during extraction: {ex.Message}");
            return 1;
        }

        return 0;
    }

    private async Task<int> TestToolOnFile(ExtractOptions settings)
    {
        if (string.IsNullOrEmpty(settings.SourcePath))
        {
            AnsiConsole.WriteLine("Error: --source is required for testing.");
            return 1;
        }

        try
        {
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

            var content = File.ReadAllText(settings.SourcePath);
            var args = new Dictionary<string, object?>
            {
                ["content"] = content,
                ["language"] = "cs" // Assume C# for now
            };

            AnsiConsole.WriteLine($"Testing '{settings.TestTool}' tool on {settings.SourcePath}...");
            var result = await client.CallToolAsync(settings.TestTool, args);
            ToolResponseFormatter.Format(result, settings.TestTool);
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during tool test: {ex.Message}");
            return 1;
        }

        return 0;
    }

    private async Task<int> TestEmbeddingService(ExtractOptions settings)
    {
        try
        {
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

            // Test embedding generation
            var args = new Dictionary<string, object?>
            {
                ["text"] =
                    "This is a test sentence for embedding generation to verify the OllamaSharp integration works correctly."
            };

            AnsiConsole.WriteLine("Testing embedding service via memory operations...");
            var result = await client.CallToolAsync("add_memory", new Dictionary<string, object?>
            {
                ["content"] = "Test memo to verify embedding service integration with OllamaSharp API",
                ["tags"] = new[] { "test", "embedding", "ollamasharp" },
                ["importance"] = 5
            });
            ToolResponseFormatter.Format(result, "add_memory");

            // Test search to verify embeddings work for retrieval
            var searchResult = await client.CallToolAsync("search_memories", new Dictionary<string, object?>
            {
                ["query"] = "embedding service test",
                ["limit"] = 5
            });
            ToolResponseFormatter.Format(searchResult, "search_memories");
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during embedding service test: {ex.Message}");
            return 1;
        }

        return 0;
    }

    private async Task<int> TestJetBrainsTools(ExtractOptions settings)
    {
        try
        {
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

            var target = settings.JetBrainsTarget ?? FindDefaultJetBrainsTarget();
            var tools = ParseJetBrainsToolSelection(settings.JetBrainsTool);

            var progress = AnsiConsole.Progress()
                .AutoRefresh(true)
                .AutoClear(false)
                .Columns(new TaskDescriptionColumn(), new ProgressBarColumn(), new PercentageColumn(),
                    new RemainingTimeColumn(), new SpinnerColumn());

            foreach (var tool in tools)
                await progress.StartAsync(async ctx =>
                {
                    var task = ctx.AddTask($"Running {tool} on {Path.GetFileName(target)}");
                    task.MaxValue = 100;

                    task.Value = 10;
                    var toolName = tool == "inspectcode" ? "inspect_code" : "cleanup_code";
                    var args = new Dictionary<string, object?>
                    {
                        ["targetPath"] = target
                    };

                    AnsiConsole.WriteLine($"🔧 Calling {toolName} tool on {target}...");
                    var result = await client.CallToolAsync(toolName, args);
                    task.Value = 90;

                    ToolResponseFormatter.Format(result, toolName);
                    task.Value = 100;
                });

            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during JetBrains tool testing: {ex.Message}");
            return 1;
        }
    }

    private string FindDefaultJetBrainsTarget()
    {
        var currentDir = Directory.GetCurrentDirectory();

        // Priority: .sln files, then .csproj files, then configured default
        var slnFiles = Directory.GetFiles(currentDir, "*.sln");
        if (slnFiles.Any()) return slnFiles.First();

        var projFiles = Directory.GetFiles(currentDir, "*.csproj");
        if (projFiles.Any()) return projFiles.First();

        // Fallback to configured default
        return "lmcp.sln";
    }

    private List<string> ParseJetBrainsToolSelection(string toolSelection)
    {
        return toolSelection.ToLower() switch
        {
            "inspectcode" => ["inspectcode"],
            "cleanupcode" => ["cleanupcode"],
            "both" => ["inspectcode", "cleanupcode"],
            _ => throw new ArgumentException($"Unknown JetBrains tool: {toolSelection}")
        };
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

    private async Task<int> TestTextAnalysisTools(ExtractOptions settings)
    {
        if (string.IsNullOrEmpty(settings.SourcePath))
        {
            AnsiConsole.WriteLine("Error: --source is required for text analysis testing.");
            return 1;
        }

        try
        {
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

            var content = File.ReadAllText(settings.SourcePath);

            AnsiConsole.WriteLine($"🔍 Testing text analysis tools on {settings.SourcePath}...");

            // Test count_words
            var wordCountArgs = new Dictionary<string, object?> { ["text"] = content };
            var wordResult = await client.CallToolAsync("count_words", wordCountArgs);
            ToolResponseFormatter.Format(wordResult, "count_words");

            // Test count_lines
            var lineCountArgs = new Dictionary<string, object?> { ["text"] = content };
            var lineResult = await client.CallToolAsync("count_lines", lineCountArgs);
            ToolResponseFormatter.Format(lineResult, "count_lines");

            // Test get_text_stats
            var statsArgs = new Dictionary<string, object?> { ["text"] = content };
            var statsResult = await client.CallToolAsync("get_text_stats", statsArgs);
            ToolResponseFormatter.Format(statsResult, "get_text_stats");
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during text analysis testing: {ex.Message}");
            return 1;
        }

        return 0;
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