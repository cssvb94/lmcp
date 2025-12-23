using System.Net.Sockets;
using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Utilities;
using ModelContextProtocol.Client;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

/// <summary>
/// Command for Git version control operations using LMCP MCP tools
/// </summary>
public class GitCommand : AsyncCommand<GitOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, GitOptions settings)
    {
        try
        {
            if (string.IsNullOrEmpty(settings.Command))
            {
                AnsiConsole.MarkupLine("[red]Error: Command is required (status, add, commit, push, pull, log).[/]");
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

            string toolName;
            var args = new Dictionary<string, object?>();

            switch (settings.Command.ToLower())
            {
                case "status":
                    toolName = "get_status";
                    args["repoPath"] = GetRepoPath(settings);
                    AnsiConsole.WriteLine($"📊 Getting git status for {settings.RepoPath ?? "current directory"}...");
                    break;

                case "add":
                    toolName = "add_files";
                    args["repoPath"] = GetRepoPath(settings);
                    var files = ParseFiles(settings.Files);
                    args["files"] = files;
                    AnsiConsole.WriteLine($"➕ Adding files: {string.Join(", ", files)}");
                    break;

                case "commit":
                    toolName = "commit_changes";
                    args["repoPath"] = GetRepoPath(settings);
                    args["message"] = settings.Message ?? throw new ArgumentException("Commit message is required");
                    args["commitAll"] = settings.CommitAll;
                    AnsiConsole.WriteLine($"💾 Committing changes: {settings.Message}");
                    break;

                case "push":
                    toolName = "push_changes";
                    args["repoPath"] = GetRepoPath(settings);
                    args["remote"] = settings.Remote ?? "origin";
                    if (!string.IsNullOrEmpty(settings.Branch)) args["branch"] = settings.Branch;
                    AnsiConsole.WriteLine($"⬆️ Pushing to {settings.Remote ?? "origin"}/{settings.Branch ?? "current"}");
                    break;

                case "pull":
                    toolName = "pull_changes";
                    args["repoPath"] = GetRepoPath(settings);
                    args["remote"] = settings.Remote ?? "origin";
                    if (!string.IsNullOrEmpty(settings.Branch)) args["branch"] = settings.Branch;
                    AnsiConsole.WriteLine($"⬇️ Pulling from {settings.Remote ?? "origin"}/{settings.Branch ?? "current"}");
                    break;

                case "log":
                    toolName = "get_log";
                    args["repoPath"] = GetRepoPath(settings);
                    args["maxCount"] = settings.MaxCount ?? 10;
                    if (!string.IsNullOrEmpty(settings.Author)) args["author"] = settings.Author;
                    if (!string.IsNullOrEmpty(settings.Range)) args["range"] = settings.Range;
                    AnsiConsole.WriteLine($"📝 Getting git log ({settings.MaxCount ?? 10} commits)...");
                    break;

                default:
                    AnsiConsole.MarkupLine($"[red]Error: Unknown command '{settings.Command}'. Use: status, add, commit, push, pull, log.[/]");
                    return 1;
            }

            var result = await client.CallToolAsync(toolName, args);
            ToolResponseFormatter.Format(result, toolName);

            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during git operation: {ex.Message}");
            return 1;
        }
    }

    private static string GetRepoPath(GitOptions settings)
    {
        return settings.RepoPath ?? Directory.GetCurrentDirectory();
    }

    private static string[] ParseFiles(string? files)
    {
        if (string.IsNullOrEmpty(files))
            return new[] { "." };

        return files.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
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