using System.Net.Sockets;
using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Utilities;
using ModelContextProtocol.Client;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

/// <summary>
/// Command for .NET CLI operations using LMCP MCP tools
/// </summary>
public class DotNetCommand : AsyncCommand<DotNetOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, DotNetOptions settings)
    {
        try
        {
            if (string.IsNullOrEmpty(settings.Command))
            {
                AnsiConsole.MarkupLine("[red]Error: Command is required (build, test, format, add-package, restore, publish).[/]");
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
                case "build":
                    toolName = "build_project";
                    args["projectPath"] = GetProjectPath(settings);
                    args["configuration"] = settings.Configuration ?? "Debug";
                    if (!string.IsNullOrEmpty(settings.Framework)) args["framework"] = settings.Framework;
                    if (!string.IsNullOrEmpty(settings.OutputDir)) args["outputDir"] = settings.OutputDir;
                    if (!string.IsNullOrEmpty(settings.AdditionalOptions)) args["additionalOptions"] = settings.AdditionalOptions;
                    AnsiConsole.WriteLine($"🔨 Building project {settings.ProjectPath}...");
                    break;

                case "test":
                    toolName = "run_tests";
                    args["projectPath"] = GetProjectPath(settings);
                    args["configuration"] = settings.Configuration ?? "Debug";
                    if (!string.IsNullOrEmpty(settings.Filter)) args["filter"] = settings.Filter;
                    args["outputFormat"] = settings.Format ?? "console";
                    if (!string.IsNullOrEmpty(settings.ResultsFile)) args["resultsFile"] = settings.ResultsFile;
                    if (!string.IsNullOrEmpty(settings.AdditionalOptions)) args["additionalOptions"] = settings.AdditionalOptions;
                    AnsiConsole.WriteLine($"🧪 Running tests for {settings.ProjectPath}...");
                    break;

                case "format":
                    toolName = "format_code";
                    args["path"] = GetProjectPath(settings);
                    args["formatType"] = settings.Format ?? "all";
                    args["fix"] = settings.Fix;
                    if (!string.IsNullOrEmpty(settings.AdditionalOptions)) args["additionalOptions"] = settings.AdditionalOptions;
                    AnsiConsole.WriteLine($"🎨 Formatting code at {settings.ProjectPath}...");
                    break;

                case "add-package":
                    toolName = "add_package";
                    args["projectPath"] = GetProjectPath(settings);
                    args["packageName"] = settings.Package ?? throw new ArgumentException("Package name is required for add-package command");
                    if (!string.IsNullOrEmpty(settings.Version)) args["version"] = settings.Version;
                    if (!string.IsNullOrEmpty(settings.Source)) args["source"] = settings.Source;
                    if (!string.IsNullOrEmpty(settings.AdditionalOptions)) args["additionalOptions"] = settings.AdditionalOptions;
                    AnsiConsole.WriteLine($"📦 Adding package {settings.Package} to {settings.ProjectPath}...");
                    break;

                case "restore":
                    toolName = "restore_packages";
                    args["projectPath"] = GetProjectPath(settings);
                    if (!string.IsNullOrEmpty(settings.Source)) args["source"] = settings.Source;
                    if (!string.IsNullOrEmpty(settings.AdditionalOptions)) args["additionalOptions"] = settings.AdditionalOptions;
                    AnsiConsole.WriteLine($"🔄 Restoring packages for {settings.ProjectPath}...");
                    break;

                case "publish":
                    toolName = "publish_project";
                    args["projectPath"] = GetProjectPath(settings);
                    args["configuration"] = settings.Configuration ?? "Release";
                    if (!string.IsNullOrEmpty(settings.Framework)) args["framework"] = settings.Framework;
                    if (!string.IsNullOrEmpty(settings.OutputDir)) args["outputDir"] = settings.OutputDir;
                    if (!string.IsNullOrEmpty(settings.Runtime)) args["runtime"] = settings.Runtime;
                    args["selfContained"] = settings.SelfContained;
                    if (!string.IsNullOrEmpty(settings.AdditionalOptions)) args["additionalOptions"] = settings.AdditionalOptions;
                    AnsiConsole.WriteLine($"📤 Publishing project {settings.ProjectPath}...");
                    break;

                default:
                    AnsiConsole.MarkupLine($"[red]Error: Unknown command '{settings.Command}'. Use: build, test, format, add-package, restore, publish.[/]");
                    return 1;
            }

            var result = await client.CallToolAsync(toolName, args);
            ToolResponseFormatter.Format(result, toolName);

            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteLine($"Error during dotnet operation: {ex.Message}");
            return 1;
        }
    }

    private static string GetProjectPath(DotNetOptions settings)
    {
        var path = settings.ProjectPath;
        if (string.IsNullOrEmpty(path))
        {
            // For format command, path can be a directory
            if (settings.Command.ToLower() == "format")
                path = Directory.GetCurrentDirectory();
            else
                throw new ArgumentException("Project path is required");
        }
        return Path.GetFullPath(path);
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