using System.Net.Sockets;
using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Utilities;
using ModelContextProtocol.Client;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

// Firm Rule: This CLI client ONLY uses MCP SSE protocol for debugging LMCP SSE Server.
// No direct HTTP requests, curl, or external tools allowed - all interactions via SSE.

public class MemoCommand : AsyncCommand<MemoOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, MemoOptions settings)
    {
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

            switch (settings.Subcommand.ToLower())
            {
                case "add":
                    return await AddMemoAsync(client, settings);
                case "search":
                    return await SearchMemosAsync(client, settings);
                case "list":
                    return await ListMemosAsync(client, settings);
                default:
                    AnsiConsole.WriteLine(
                        $"Unknown subcommand: {settings.Subcommand}. Use 'add', 'search', or 'list'.");
                    return 1;
            }
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during memo operation: {ex.Message}");
            return 1;
        }
    }

    private async Task<int> AddMemoAsync(McpClient client, MemoOptions settings)
    {
        if (string.IsNullOrEmpty(settings.Content))
        {
            AnsiConsole.WriteLine("Error: --content is required for add subcommand.");
            return 1;
        }

        try
        {
            // Detect project path
            var projectPath = DetectProjectRoot();
            if (string.IsNullOrEmpty(projectPath))
            {
                AnsiConsole.WriteLine("Error: Could not detect project root. Please ensure you're in a project directory.");
                return 1;
            }

            var args = new Dictionary<string, object?>
            {
                ["projectPath"] = projectPath,
                ["content"] = settings.Content,
                ["importance"] = Math.Max(0, Math.Min(10, settings.Importance))
            };

            if (!string.IsNullOrEmpty(settings.Tags))
            {
                var tags = settings.Tags.Split(',').Select(t => t.Trim()).Where(t => !string.IsNullOrEmpty(t))
                    .ToArray();
                args["tags"] = tags;
            }

            AnsiConsole.WriteLine($"Adding memo to project: {projectPath}");
            var result = await client.CallToolAsync("add_memory", args);
            ToolResponseFormatter.Format(result, "add_memory");
            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error adding memo: {ex.Message}");
            return 1;
        }
    }

    private async Task<int> SearchMemosAsync(McpClient client, MemoOptions settings)
    {
        if (string.IsNullOrEmpty(settings.Query))
        {
            AnsiConsole.WriteLine("Error: --query is required for search subcommand.");
            return 1;
        }

        try
        {
            // Detect project path
            var projectPath = DetectProjectRoot();
            if (string.IsNullOrEmpty(projectPath))
            {
                AnsiConsole.WriteLine("Error: Could not detect project root. Please ensure you're in a project directory.");
                return 1;
            }

            var args = new Dictionary<string, object?>
            {
                ["projectPath"] = projectPath,
                ["query"] = settings.Query,
                ["limit"] = Math.Max(1, Math.Min(100, settings.Limit)),
                ["threshold"] = Math.Max(0.0, Math.Min(1.0, settings.Threshold))
            };

            AnsiConsole.WriteLine($"Searching memos in project '{projectPath}' for '{settings.Query}'...");
            var result = await client.CallToolAsync("search_memories", args);
            ToolResponseFormatter.Format(result, "search_memories");
            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error searching memos: {ex.Message}");
            return 1;
        }
    }

    private async Task<int> ListMemosAsync(McpClient client, MemoOptions settings)
    {
        try
        {
            // Detect project path
            var projectPath = DetectProjectRoot();
            if (string.IsNullOrEmpty(projectPath))
            {
                AnsiConsole.WriteLine("Error: Could not detect project root. Please ensure you're in a project directory.");
                return 1;
            }

            var args = new Dictionary<string, object?>
            {
                ["projectPath"] = projectPath,
                ["limit"] = Math.Max(1, Math.Min(100, settings.Limit))
            };

            AnsiConsole.WriteLine($"Listing memos in project: {projectPath}");
            var result = await client.CallToolAsync("list_memories", args);
            ToolResponseFormatter.Format(result, "list_memories");
            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error listing memos: {ex.Message}");
            return 1;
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
            AnsiConsole.WriteLine("LMCP server health check passed (via SSE).");
            return true;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"LMCP server health check failed (via SSE): {ex.Message}");
            return false;
        }
    }

    private static string DetectProjectRoot()
    {
        var currentDir = Directory.GetCurrentDirectory();
        var directory = new DirectoryInfo(currentDir);

        // Walk up the directory tree looking for project markers
        while (directory != null)
        {
            // .NET projects
            if (directory.GetFiles("*.sln").Any() ||
                directory.GetFiles("*.csproj").Any())
                return directory.FullName;

            // Node.js projects
            if (File.Exists(Path.Combine(directory.FullName, "package.json")))
                return directory.FullName;

            // Python projects
            if (File.Exists(Path.Combine(directory.FullName, "requirements.txt")) ||
                File.Exists(Path.Combine(directory.FullName, "pyproject.toml")))
                return directory.FullName;

            // Go projects
            if (File.Exists(Path.Combine(directory.FullName, "go.mod")))
                return directory.FullName;

            // Rust projects
            if (File.Exists(Path.Combine(directory.FullName, "Cargo.toml")))
                return directory.FullName;

            // Java projects
            if (directory.GetFiles("*.gradle").Any() ||
                File.Exists(Path.Combine(directory.FullName, "pom.xml")))
                return directory.FullName;

            directory = directory.Parent;
        }

        return currentDir; // Fallback to current directory
    }
}