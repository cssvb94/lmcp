using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using LMCP.Core.Models.JetBrains;
using LMCP.Server.Configuration;
using Microsoft.Extensions.Options;

namespace LMCP.Server.Services.JetBrains;

/// <summary>
///     Service for executing JetBrains ReSharper CLI commands
/// </summary>
public class JetBrainsCliService : IJetBrainsCliService
{
    private readonly ILogger<JetBrainsCliService> _logger;
    private readonly JetBrainsSettings _settings;

    public JetBrainsCliService(
        ILogger<JetBrainsCliService> logger,
        IOptions<JetBrainsSettings> settings)
    {
        _logger = logger;
        _settings = settings.Value;
    }

    public async Task<InspectCodeResult> InspectAsync(string targetPath, string? profile = null,
        Dictionary<string, string>? additionalOptions = null)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("🔍 Starting ReSharper InspectCode for {TargetPath}", targetPath);

        var tempXmlFile = Path.Combine(Path.GetTempPath(), $"inspectcode_{Guid.NewGuid():N}.xml");
        try
        {
            var args = new StringBuilder();
            args.Append($"inspectcode \"{targetPath}\" --output=\"{tempXmlFile}\" --format=Xml");

            if (!string.IsNullOrEmpty(profile)) args.Append($" --profile=\"{profile}\"");

            if (additionalOptions != null)
                foreach (var opt in additionalOptions)
                    args.Append($" --{opt.Key}=\"{opt.Value}\"");

            var processResult = await ExecuteInspectCodeAsync(args.ToString());

            var result = new InspectCodeResult
            {
                TargetPath = targetPath,
                Success = processResult.ExitCode == 0 ||
                          (processResult.ExitCode == 1 &&
                           File.Exists(tempXmlFile)), // 1 means issues found, check for output file
                ExecutionTime = stopwatch.Elapsed
            };

            if (File.Exists(tempXmlFile))
            {
                var xmlContent = await File.ReadAllTextAsync(tempXmlFile);
                ParseInspectCodeXml(xmlContent, result);
                File.Delete(tempXmlFile);
            }
            else if (processResult.ExitCode != 0)
            {
                result.Success = false;
                result.ErrorMessage = processResult.Error;
            }

            _logger.LogInformation("✅ InspectCode completed in {ElapsedMs}ms with {IssueCount} issues",
                stopwatch.ElapsedMilliseconds, result.Issues.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ InspectCode failed for {TargetPath}", targetPath);
            return new InspectCodeResult
            {
                Success = false,
                ErrorMessage = ex.Message,
                TargetPath = targetPath,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<CleanupCodeResult> CleanupAsync(string targetPath, string? profile = null,
        Dictionary<string, string>? additionalOptions = null)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("🧹 Starting ReSharper CleanupCode for {TargetPath}", targetPath);

        try
        {
            var args = new StringBuilder();
            args.Append($"cleanupcode \"{targetPath}\"");

            if (!string.IsNullOrEmpty(profile)) args.Append($" --profile=\"{profile}\"");

            if (additionalOptions != null)
                foreach (var opt in additionalOptions)
                    args.Append($" --{opt.Key}=\"{opt.Value}\"");

            var processResult = await ExecuteCleanupCodeAsync(args.ToString());

            var result = new CleanupCodeResult
            {
                TargetPath = targetPath,
                Success = processResult.ExitCode == 0,
                ExecutionTime = stopwatch.Elapsed,
                ErrorMessage = processResult.ExitCode != 0 ? processResult.Error : null
            };

            // Parse stdout for modified files using sophisticated pattern matching
            if (result.Success && !string.IsNullOrEmpty(processResult.Output))
                result.ModifiedFiles.AddRange(ParseModifiedFilesFromOutput(processResult.Output));

            _logger.LogInformation("✅ CleanupCode completed in {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ CleanupCode failed for {TargetPath}", targetPath);
            return new CleanupCodeResult
            {
                Success = false,
                ErrorMessage = ex.Message,
                TargetPath = targetPath,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    private async Task<ProcessResult> ExecuteInspectCodeAsync(string args)
    {
        // Use configured InspectCode path or fallback to dotnet jb
        var command = _settings.InspectCodePath ?? "dotnet jb inspectcode";
        return await ExecuteCommandAsync(command, args);
    }

    private async Task<ProcessResult> ExecuteCleanupCodeAsync(string args)
    {
        // Use configured CleanupCode path or fallback to dotnet jb
        var command = _settings.CleanupCodePath ?? "dotnet jb cleanupcode";
        return await ExecuteCommandAsync(command, args);
    }

    private async Task<ProcessResult> ExecuteCommandAsync(string command, string args)
    {
        // Split command into executable and arguments if needed
        var commandParts = command.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var fileName = commandParts[0];
        var commandArgs = commandParts.Length > 1 ? $"{commandParts[1]} {args}" : args;

        var processStartInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = commandArgs,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Directory.GetCurrentDirectory()
        };

        using var process = new Process { StartInfo = processStartInfo };
        _logger.LogDebug("🔧 Executing: {Command} {Args}", command, args);

        process.Start();

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();

        await Task.WhenAll(outputTask, errorTask);
        await process.WaitForExitAsync();

        return new ProcessResult
        {
            Output = await outputTask,
            Error = await errorTask,
            ExitCode = process.ExitCode
        };
    }

    private List<string> ParseModifiedFilesFromOutput(string output)
    {
        var modifiedFiles = new List<string>();
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        // Look for various ReSharper CleanupCode output patterns
        var patterns = new[]
        {
            // "Cleanup: Applied 5 fixes to 'C:\path\to\file.cs'"
            @"Cleanup: Applied \d+ fixes to '([^']+)'",
            // "Fixed: C:\path\to\file.cs"
            @"Fixed:\s*([^\r\n]+)",
            // "C:\path\to\file.cs - fixed"
            @"^([^\r\n]+\.cs[^\r\n]*)\s*-\s*fixed",
            // "Processing: C:\path\to\file.cs (modified)"
            @"Processing:\s*([^\r\n]+\.cs[^\r\n]*)\s*\(modified\)",
            // Lines that contain .cs and indicate modification
            @"^([^\r\n]*\b\w+\.cs\b[^\r\n]*)$",
            // VB.NET files too
            @"^([^\r\n]*\b\w+\.vb\b[^\r\n]*)$"
        };

        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();
            if (string.IsNullOrEmpty(trimmedLine)) continue;

            foreach (var pattern in patterns)
            {
                var match = Regex.Match(trimmedLine, pattern, RegexOptions.IgnoreCase);
                if (match.Success && match.Groups.Count > 1)
                {
                    var filePath = match.Groups[1].Value.Trim('\'', '"', ' ', '\t');
                    if (!string.IsNullOrEmpty(filePath) &&
                        (filePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                         filePath.EndsWith(".vb", StringComparison.OrdinalIgnoreCase)))
                        // Validate it's a reasonable file path
                        if (filePath.Contains("\\") || filePath.Contains("/") ||
                            Path.IsPathRooted(filePath))
                        {
                            modifiedFiles.Add(filePath);
                            break; // Found a match, no need to check other patterns
                        }
                }
            }
        }

        return modifiedFiles.Distinct().ToList();
    }

    private void ParseInspectCodeXml(string xml, InspectCodeResult result)
    {
        var xmlDoc = new XmlDocument();
        xmlDoc.LoadXml(xml);

        var issueNodes = xmlDoc.SelectNodes("//Issue");
        if (issueNodes != null)
            foreach (XmlNode node in issueNodes)
            {
                var issue = new JetBrainsIssue
                {
                    TypeId = node.Attributes?["TypeId"]?.Value ?? "Unknown",
                    File = node.Attributes?["File"]?.Value ?? "Unknown",
                    Message = node.SelectSingleNode("Message")?.InnerText ??
                              node.Attributes?["Message"]?.Value ?? "",
                    Offset = ParseInt(node.Attributes?["Offset"]?.Value),
                    Line = ParseInt(node.Attributes?["Line"]?.Value),
                    Severity = node.Attributes?["Severity"]?.Value ?? MapSeverityFromTypeId(
                        node.Attributes?["TypeId"]?.Value ?? "")
                };

                result.Issues.Add(issue);
            }
    }

    private string MapSeverityFromTypeId(string typeId)
    {
        // Map common ReSharper issue types to severities
        if (typeId.Contains("Error") || typeId.Contains("Fatal") || typeId.Contains("Critical"))
            return "ERROR";

        if (typeId.Contains("Warning") || typeId.Contains("Style") || typeId.Contains("Convention"))
            return "WARNING";

        if (typeId.Contains("Suggestion") || typeId.Contains("Hint") || typeId.Contains("Info"))
            return "SUGGESTION";

        // Default to WARNING for unknown types
        return "WARNING";
    }

    private int ParseInt(string? value)
    {
        return int.TryParse(value, out var result) ? result : 0;
    }

    private record ProcessResult
    {
        public string Output { get; init; } = string.Empty;
        public string Error { get; init; } = string.Empty;
        public int ExitCode { get; init; }
    }
}