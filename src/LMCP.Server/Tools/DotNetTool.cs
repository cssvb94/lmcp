using System.ComponentModel;
using System.Diagnostics;
using ModelContextProtocol.Server;

namespace LMCP.Server.Tools;

/// <summary>
///     MCP tools for .NET CLI operations
/// </summary>
[McpServerToolType]
public class DotNetTool
{
    [McpServerTool]
    [Description("Builds a .NET project or solution")]
    public BuildResult build_project(
        [Description("Path to the project (.csproj) or solution (.sln) file")]
        string projectPath,
        [Description("Build configuration (Debug, Release, etc.)")]
        string configuration = "Debug",
        [Description("Target framework (e.g., net8.0, net10.0)")]
        string? framework = null,
        [Description("Output directory for build artifacts")]
        string? outputDir = null,
        [Description("Additional build options as space-separated string")]
        string? additionalOptions = null,
        ILogger<DotNetTool>? logger = null)
    {
        logger?.LogInformation("🔨 Building project: {ProjectPath}", projectPath);

        var result = new BuildResult
        {
            ProjectPath = projectPath,
            Configuration = configuration,
            Framework = framework,
            OutputDir = outputDir
        };

        try
        {
            var arguments = $"build \"{projectPath}\" --configuration {configuration}";

            if (!string.IsNullOrEmpty(framework))
                arguments += $" --framework {framework}";

            if (!string.IsNullOrEmpty(outputDir))
                arguments += $" --output \"{outputDir}\"";

            if (!string.IsNullOrEmpty(additionalOptions))
                arguments += $" {additionalOptions}";

            var (success, output, error) = RunDotNetCommand(arguments, logger);

            result.Success = success;
            result.Output = output;
            result.Error = error;

            logger?.LogInformation("✅ Build completed: {Success}", success);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            logger?.LogError(ex, "❌ Build failed");
        }

        return result;
    }

    [McpServerTool]
    [Description("Runs tests for a .NET project or solution")]
    public TestResult run_tests(
        [Description("Path to the project (.csproj) or solution (.sln) file")]
        string projectPath,
        [Description("Build configuration (Debug, Release, etc.)")]
        string configuration = "Debug",
        [Description("Test filter expression")]
        string? filter = null,
        [Description("Output format (console, trx, html, etc.)")]
        string outputFormat = "console",
        [Description("Output file path for test results")]
        string? resultsFile = null,
        [Description("Additional test options as space-separated string")]
        string? additionalOptions = null,
        ILogger<DotNetTool>? logger = null)
    {
        logger?.LogInformation("🧪 Running tests for: {ProjectPath}", projectPath);

        var result = new TestResult
        {
            ProjectPath = projectPath,
            Configuration = configuration,
            Filter = filter,
            OutputFormat = outputFormat,
            ResultsFile = resultsFile
        };

        try
        {
            var arguments = $"test \"{projectPath}\" --configuration {configuration}";

            if (!string.IsNullOrEmpty(filter))
                arguments += $" --filter \"{filter}\"";

            if (!string.IsNullOrEmpty(resultsFile))
                arguments += $" --logger \"trx;LogFileName={resultsFile}\"";

            if (!string.IsNullOrEmpty(additionalOptions))
                arguments += $" {additionalOptions}";

            var (success, output, error) = RunDotNetCommand(arguments, logger);

            result.Success = success;
            result.Output = output;
            result.Error = error;

            // Parse test results from output if console format
            if (outputFormat == "console" && !string.IsNullOrEmpty(output))
            {
                result.ParseResults(output);
            }

            logger?.LogInformation("✅ Tests completed: {Success}", success);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            logger?.LogError(ex, "❌ Tests failed");
        }

        return result;
    }

    [McpServerTool]
    [Description("Formats .NET code using dotnet format")]
    public FormatResult format_code(
        [Description("Path to the project (.csproj), solution (.sln), or directory")]
        string path,
        [Description("Format type (whitespace, style, analyzers, all)")]
        string formatType = "all",
        [Description("Additional format options as space-separated string")]
        string? additionalOptions = null,
        [Description("Fix formatting issues automatically")]
        bool fix = false,
        ILogger<DotNetTool>? logger = null)
    {
        logger?.LogInformation("🎨 Formatting code at: {Path}", path);

        var result = new FormatResult
        {
            Path = path,
            FormatType = formatType,
            Fix = fix
        };

        try
        {
            var arguments = $"format";

            if (formatType != "all")
                arguments += $" {formatType}";

            arguments += $" \"{path}\"";

            if (!string.IsNullOrEmpty(additionalOptions))
                arguments += $" {additionalOptions}";

            var (success, output, error) = RunDotNetCommand(arguments, logger);

            result.Success = success;
            result.Output = output;
            result.Error = error;

            logger?.LogInformation("✅ Formatting completed: {Success}", success);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            logger?.LogError(ex, "❌ Formatting failed");
        }

        return result;
    }

    [McpServerTool]
    [Description("Adds a NuGet package to a .NET project")]
    public PackageResult add_package(
        [Description("Path to the project (.csproj) file")]
        string projectPath,
        [Description("Package name and optional version (e.g., 'Newtonsoft.Json' or 'Newtonsoft.Json/13.0.1')")]
        string packageName,
        [Description("Package version (if not specified in packageName)")]
        string? version = null,
        [Description("Package source URL or name")]
        string? source = null,
        [Description("Additional package options as space-separated string")]
        string? additionalOptions = null,
        ILogger<DotNetTool>? logger = null)
    {
        logger?.LogInformation("📦 Adding package {Package} to {ProjectPath}", packageName, projectPath);

        var result = new PackageResult
        {
            ProjectPath = projectPath,
            PackageName = packageName,
            Version = version,
            Source = source
        };

        try
        {
            var arguments = $"add \"{projectPath}\" package {packageName}";

            if (!string.IsNullOrEmpty(version))
                arguments += $"/{version}";

            if (!string.IsNullOrEmpty(source))
                arguments += $" --source \"{source}\"";

            if (!string.IsNullOrEmpty(additionalOptions))
                arguments += $" {additionalOptions}";

            var (success, output, error) = RunDotNetCommand(arguments, logger);

            result.Success = success;
            result.Output = output;
            result.Error = error;

            logger?.LogInformation("✅ Package addition completed: {Success}", success);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            logger?.LogError(ex, "❌ Package addition failed");
        }

        return result;
    }

    [McpServerTool]
    [Description("Restores NuGet packages for a .NET project or solution")]
    public RestoreResult restore_packages(
        [Description("Path to the project (.csproj) or solution (.sln) file")]
        string projectPath,
        [Description("Package source URL or name")]
        string? source = null,
        [Description("Additional restore options as space-separated string")]
        string? additionalOptions = null,
        ILogger<DotNetTool>? logger = null)
    {
        logger?.LogInformation("🔄 Restoring packages for: {ProjectPath}", projectPath);

        var result = new RestoreResult
        {
            ProjectPath = projectPath,
            Source = source
        };

        try
        {
            var arguments = $"restore \"{projectPath}\"";

            if (!string.IsNullOrEmpty(source))
                arguments += $" --source \"{source}\"";

            if (!string.IsNullOrEmpty(additionalOptions))
                arguments += $" {additionalOptions}";

            var (success, output, error) = RunDotNetCommand(arguments, logger);

            result.Success = success;
            result.Output = output;
            result.Error = error;

            logger?.LogInformation("✅ Package restore completed: {Success}", success);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            logger?.LogError(ex, "❌ Package restore failed");
        }

        return result;
    }

    [McpServerTool]
    [Description("Publishes a .NET project")]
    public PublishResult publish_project(
        [Description("Path to the project (.csproj) file")]
        string projectPath,
        [Description("Build configuration (Debug, Release, etc.)")]
        string configuration = "Release",
        [Description("Target framework (e.g., net8.0, net10.0)")]
        string? framework = null,
        [Description("Output directory for published artifacts")]
        string? outputDir = null,
        [Description("Runtime identifier (e.g., win-x64, linux-x64)")]
        string? runtime = null,
        [Description("Publish as self-contained application")]
        bool selfContained = false,
        [Description("Additional publish options as space-separated string")]
        string? additionalOptions = null,
        ILogger<DotNetTool>? logger = null)
    {
        logger?.LogInformation("📤 Publishing project: {ProjectPath}", projectPath);

        var result = new PublishResult
        {
            ProjectPath = projectPath,
            Configuration = configuration,
            Framework = framework,
            OutputDir = outputDir,
            Runtime = runtime,
            SelfContained = selfContained
        };

        try
        {
            var arguments = $"publish \"{projectPath}\" --configuration {configuration}";

            if (!string.IsNullOrEmpty(framework))
                arguments += $" --framework {framework}";

            if (!string.IsNullOrEmpty(outputDir))
                arguments += $" --output \"{outputDir}\"";

            if (!string.IsNullOrEmpty(runtime))
                arguments += $" --runtime {runtime}";

            if (selfContained)
                arguments += " --self-contained";

            if (!string.IsNullOrEmpty(additionalOptions))
                arguments += $" {additionalOptions}";

            var (success, output, error) = RunDotNetCommand(arguments, logger);

            result.Success = success;
            result.Output = output;
            result.Error = error;

            logger?.LogInformation("✅ Publishing completed: {Success}", success);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            logger?.LogError(ex, "❌ Publishing failed");
        }

        return result;
    }

    private static (bool success, string output, string error) RunDotNetCommand(string arguments, ILogger? logger = null)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo);
        if (process == null)
        {
            return (false, "", "Failed to start dotnet process");
        }

        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();

        var success = process.ExitCode == 0;

        logger?.LogDebug("dotnet {Arguments} exited with code {ExitCode}", arguments, process.ExitCode);

        return (success, output, error);
    }
}

public class BuildResult
{
    public bool Success { get; set; }
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
    public string ProjectPath { get; set; } = string.Empty;
    public string Configuration { get; set; } = string.Empty;
    public string? Framework { get; set; }
    public string? OutputDir { get; set; }
}

public class TestResult
{
    public bool Success { get; set; }
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
    public string ProjectPath { get; set; } = string.Empty;
    public string Configuration { get; set; } = string.Empty;
    public string? Filter { get; set; }
    public string OutputFormat { get; set; } = string.Empty;
    public string? ResultsFile { get; set; }
    public int TotalTests { get; set; }
    public int PassedTests { get; set; }
    public int FailedTests { get; set; }
    public int SkippedTests { get; set; }

    public void ParseResults(string output)
    {
        // Simple parsing for test results
        var lines = output.Split('\n');
        foreach (var line in lines)
        {
            if (line.Contains("Total:"))
            {
                // Parse "Total: 10, Passed: 8, Failed: 2, Skipped: 0"
                var parts = line.Split(',');
                foreach (var part in parts)
                {
                    if (part.Contains("Total:")) TotalTests = ParseNumber(part);
                    else if (part.Contains("Passed:")) PassedTests = ParseNumber(part);
                    else if (part.Contains("Failed:")) FailedTests = ParseNumber(part);
                    else if (part.Contains("Skipped:")) SkippedTests = ParseNumber(part);
                }
            }
        }
    }

    private static int ParseNumber(string text)
    {
        var parts = text.Split(':');
        if (parts.Length > 1 && int.TryParse(parts[1].Trim(), out var number))
            return number;
        return 0;
    }
}

public class FormatResult
{
    public bool Success { get; set; }
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string FormatType { get; set; } = string.Empty;
    public bool Fix { get; set; }
}

public class PackageResult
{
    public bool Success { get; set; }
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
    public string ProjectPath { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public string? Version { get; set; }
    public string? Source { get; set; }
}

public class RestoreResult
{
    public bool Success { get; set; }
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
    public string ProjectPath { get; set; } = string.Empty;
    public string? Source { get; set; }
}

public class PublishResult
{
    public bool Success { get; set; }
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
    public string ProjectPath { get; set; } = string.Empty;
    public string Configuration { get; set; } = string.Empty;
    public string? Framework { get; set; }
    public string? OutputDir { get; set; }
    public string? Runtime { get; set; }
    public bool SelfContained { get; set; }
}