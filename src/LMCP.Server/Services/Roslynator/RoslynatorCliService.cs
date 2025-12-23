using System.Diagnostics;
using System.Text;
using System.Xml;
using LMCP.Core.Models.Roslynator;
using LMCP.Server.Configuration;

namespace LMCP.Server.Services.Roslynator;

/// <summary>
///     Service for executing Roslynator CLI commands and parsing results
/// </summary>
public class RoslynatorCliService : IRoslynatorCliService
{
    private readonly ILogger<RoslynatorCliService> _logger;
    private readonly RoslynatorSettings _settings;

    public RoslynatorCliService(
        ILogger<RoslynatorCliService> logger,
        RoslynatorSettings settings)
    {
        _logger = logger;
        _settings = settings;
    }

    /// <summary>
    ///     Analyzes a project or solution and returns diagnostics
    /// </summary>
    public async Task<RoslynatorAnalysisResult> AnalyzeAsync(
        string targetPath,
        string[]? analyzers = null,
        Dictionary<string, string>? additionalOptions = null)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("🔨 Starting Roslynator analysis for {TargetPath}", targetPath);

        try
        {
            // Roslynator CLI supports severity-level filtering directly
            // For debugging: use the exact same command that works manually
            var fullCommand = $"{_settings.ToolPath} analyze \"{targetPath}\" --output-format xml";
            var result = await ExecuteCommandAsync(fullCommand);
            var analysisResult = ParseAnalysisOutput(result.Output, result.Error, result.ExitCode);

            analysisResult.ToolName = "analyze";
            analysisResult.TargetPath = targetPath;
            analysisResult.ExecutionTime = stopwatch.Elapsed;

            _logger.LogInformation("✅ Analysis completed in {ElapsedMs}ms with {DiagnosticCount} diagnostics",
                stopwatch.ElapsedMilliseconds, analysisResult.Diagnostics.Count);

            return analysisResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Analysis failed for {TargetPath}", targetPath);
            return new RoslynatorAnalysisResult
            {
                ToolName = "analyze",
                Success = false,
                ErrorMessage = ex.Message,
                TargetPath = targetPath,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    /// <summary>
    ///     Fixes diagnostics in a project or solution
    /// </summary>
    public async Task<RoslynatorAnalysisResult> FixAsync(
        string targetPath,
        string[]? diagnostics = null,
        string[]? analyzers = null,
        Dictionary<string, string>? additionalOptions = null)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("🔧 Starting Roslynator fix for {TargetPath}", targetPath);

        try
        {
            var args = BuildFixArgs(targetPath, diagnostics, analyzers, additionalOptions);
            var fullCommand = $"{_settings.ToolPath} fix {args}";
            var result = await ExecuteCommandAsync(fullCommand);
            var fixResult = ParseFixOutput(result.Output, result.Error, result.ExitCode);

            fixResult.ToolName = "fix";
            fixResult.TargetPath = targetPath;
            fixResult.ExecutionTime = stopwatch.Elapsed;

            _logger.LogInformation("✅ Fix operation completed in {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

            return fixResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Fix operation failed for {TargetPath}", targetPath);
            return new RoslynatorAnalysisResult
            {
                ToolName = "fix",
                Success = false,
                ErrorMessage = ex.Message,
                TargetPath = targetPath,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    /// <summary>
    ///     Lists symbols from a project or solution
    /// </summary>
    public async Task<RoslynatorAnalysisResult> ListSymbolsAsync(
        string targetPath,
        string? symbolKind = null,
        string? visibility = null,
        int depth = 3,
        Dictionary<string, string>? additionalOptions = null)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("📋 Starting symbol listing for {TargetPath}", targetPath);

        try
        {
            var args = BuildListSymbolsArgs(targetPath, symbolKind, visibility, depth, additionalOptions);
            var fullCommand = $"{_settings.ToolPath} list-symbols {args}";
            var result = await ExecuteCommandAsync(fullCommand);
            var symbolsResult = ParseSymbolsOutput(result.Output, result.Error, result.ExitCode);

            symbolsResult.ToolName = "list-symbols";
            symbolsResult.TargetPath = targetPath;
            symbolsResult.ExecutionTime = stopwatch.Elapsed;

            _logger.LogInformation("✅ Symbol listing completed in {ElapsedMs}ms with {SymbolCount} symbols",
                stopwatch.ElapsedMilliseconds, symbolsResult.Symbols.Count);

            return symbolsResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Symbol listing failed for {TargetPath}", targetPath);
            return new RoslynatorAnalysisResult
            {
                ToolName = "list-symbols",
                Success = false,
                ErrorMessage = ex.Message,
                TargetPath = targetPath,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    /// <summary>
    ///     Finds specific symbols in a project or solution
    /// </summary>
    public async Task<RoslynatorAnalysisResult> FindSymbolAsync(
        string targetPath,
        string symbolName,
        string? symbolKind = null,
        Dictionary<string, string>? additionalOptions = null)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("🔍 Finding symbol '{SymbolName}' in {TargetPath}", symbolName, targetPath);

        try
        {
            var args = BuildFindSymbolArgs(targetPath, symbolName, symbolKind, additionalOptions);
            var fullCommand = $"{_settings.ToolPath} find-symbol {args}";
            var result = await ExecuteCommandAsync(fullCommand);
            var findResult = ParseSymbolsOutput(result.Output, result.Error, result.ExitCode);

            findResult.ToolName = "find-symbol";
            findResult.TargetPath = targetPath;
            findResult.ExecutionTime = stopwatch.Elapsed;

            _logger.LogInformation("✅ Symbol search completed in {ElapsedMs}ms with {SymbolCount} results",
                stopwatch.ElapsedMilliseconds, findResult.Symbols.Count);

            return findResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Symbol search failed for {TargetPath}", targetPath);
            return new RoslynatorAnalysisResult
            {
                ToolName = "find-symbol",
                Success = false,
                ErrorMessage = ex.Message,
                TargetPath = targetPath,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    /// <summary>
    ///     Formats code in a project or solution
    /// </summary>
    public async Task<RoslynatorAnalysisResult> FormatAsync(
        string targetPath,
        Dictionary<string, string>? additionalOptions = null)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("🎨 Formatting code in {TargetPath}", targetPath);

        try
        {
            var args = BuildFormatArgs(targetPath, additionalOptions);
            var fullCommand = $"{_settings.ToolPath} format {args}";
            var result = await ExecuteCommandAsync(fullCommand);
            var formatResult = ParseSimpleOutput(result.Output, result.Error, result.ExitCode);

            formatResult.ToolName = "format";
            formatResult.TargetPath = targetPath;
            formatResult.ExecutionTime = stopwatch.Elapsed;

            _logger.LogInformation("✅ Format operation completed in {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

            return formatResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Format operation failed for {TargetPath}", targetPath);
            return new RoslynatorAnalysisResult
            {
                ToolName = "format",
                Success = false,
                ErrorMessage = ex.Message,
                TargetPath = targetPath,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    /// <summary>
    ///     Spells checks code in a project or solution
    /// </summary>
    public async Task<RoslynatorAnalysisResult> SpellCheckAsync(
        string targetPath,
        string[]? scope = null,
        Dictionary<string, string>? additionalOptions = null)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("📝 Spell checking {TargetPath}", targetPath);

        try
        {
            var args = BuildSpellCheckArgs(targetPath, scope, additionalOptions);
            var fullCommand = $"{_settings.ToolPath} spellcheck {args}";
            var result = await ExecuteCommandAsync(fullCommand);
            var spellResult = ParseAnalysisOutput(result.Output, result.Error, result.ExitCode);

            spellResult.ToolName = "spellcheck";
            spellResult.TargetPath = targetPath;
            spellResult.ExecutionTime = stopwatch.Elapsed;

            _logger.LogInformation("✅ Spell check completed in {ElapsedMs}ms with {DiagnosticCount} issues",
                stopwatch.ElapsedMilliseconds, spellResult.Diagnostics.Count);

            return spellResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Spell check failed for {TargetPath}", targetPath);
            return new RoslynatorAnalysisResult
            {
                ToolName = "spellcheck",
                Success = false,
                ErrorMessage = ex.Message,
                TargetPath = targetPath,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    /// <summary>
    ///     Counts lines of code in a project or solution
    /// </summary>
    public async Task<RoslynatorAnalysisResult> CountLinesAsync(
        string targetPath,
        bool logicalLines = false,
        Dictionary<string, string>? additionalOptions = null)
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("📊 Counting {LineType} lines in {TargetPath}",
            logicalLines ? "logical" : "physical", targetPath);

        try
        {
            var command = logicalLines ? "lloc" : "loc";
            var args = BuildCountLinesArgs(targetPath, additionalOptions);
            var fullCommand = $"{_settings.ToolPath} {command} {args}";
            var result = await ExecuteCommandAsync(fullCommand);
            var countResult = ParseCountOutput(result.Output, result.Error, result.ExitCode, logicalLines);

            countResult.ToolName = logicalLines ? "lloc" : "loc";
            countResult.TargetPath = targetPath;
            countResult.ExecutionTime = stopwatch.Elapsed;

            _logger.LogInformation("✅ Line counting completed in {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

            return countResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Line counting failed for {TargetPath}", targetPath);
            return new RoslynatorAnalysisResult
            {
                ToolName = logicalLines ? "lloc" : "loc",
                Success = false,
                ErrorMessage = ex.Message,
                TargetPath = targetPath,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    private async Task<ProcessResult> ExecuteCommandAsync(string fullCommand)
    {
        // Parse the command - if it contains spaces, split into executable and arguments
        var commandParts = fullCommand.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var fileName = commandParts[0];
        var arguments = commandParts.Length > 1 ? commandParts[1] : "";

        // Find the project root (where .sln files are)
        var workingDirectory = Directory.GetCurrentDirectory();
        var projectRoot = FindProjectRoot(workingDirectory);
        if (!string.IsNullOrEmpty(projectRoot)) workingDirectory = projectRoot;

        var processStartInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = workingDirectory
        };

        using var process = new Process { StartInfo = processStartInfo };

        _logger.LogInformation("🔧 Executing Roslynator command: {FullCommand}", fullCommand);

        process.Start();

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();

        await Task.WhenAll(outputTask, errorTask);

        await process.WaitForExitAsync();

        _logger.LogDebug("🔧 Process exited with code: {ExitCode}", process.ExitCode);

        return new ProcessResult
        {
            Output = await outputTask,
            Error = await errorTask,
            ExitCode = process.ExitCode
        };
    }

    private string BuildAnalyzeArgs(
        string targetPath,
        string[]? analyzers,
        string? severity,
        Dictionary<string, string>? additionalOptions)
    {
        var args = new StringBuilder();
        args.Append($"\"{targetPath}\" --output-format {_settings.OutputFormat}");

        if (analyzers?.Any() == true)
            foreach (var analyzer in analyzers)
                args.Append($" --analyzer {analyzer}");

        // Temporarily disable severity filtering to test basic functionality
        // if (!string.IsNullOrEmpty(severity))
        // {
        //     args.Append($" --severity-level {severity}");
        // }

        // Add any additional options
        if (additionalOptions?.Any() == true)
            foreach (var option in additionalOptions)
                args.Append($" --{option.Key} {option.Value}");

        return args.ToString();
    }

    private string BuildFixArgs(
        string targetPath,
        string[]? diagnostics,
        string[]? analyzers,
        Dictionary<string, string>? additionalOptions)
    {
        var args = new StringBuilder();
        args.Append($"\"{targetPath}\"");

        if (diagnostics?.Any() == true)
            foreach (var diagnostic in diagnostics)
                args.Append($" --diagnostic-id {diagnostic}");

        if (analyzers?.Any() == true)
            foreach (var analyzer in analyzers)
                args.Append($" --analyzer {analyzer}");

        AddAdditionalOptions(args, additionalOptions);
        return args.ToString();
    }

    private string BuildListSymbolsArgs(
        string targetPath,
        string? symbolKind,
        string? visibility,
        int depth,
        Dictionary<string, string>? additionalOptions)
    {
        var args = new StringBuilder();
        args.Append($"\"{targetPath}\" --depth {depth}");

        if (!string.IsNullOrEmpty(symbolKind)) args.Append($" --symbol-kind {symbolKind}");

        if (!string.IsNullOrEmpty(visibility)) args.Append($" --visibility {visibility}");

        AddAdditionalOptions(args, additionalOptions);
        return args.ToString();
    }

    private string BuildFindSymbolArgs(
        string targetPath,
        string symbolName,
        string? symbolKind,
        Dictionary<string, string>? additionalOptions)
    {
        var args = new StringBuilder();
        args.Append($"\"{targetPath}\" \"{symbolName}\"");

        if (!string.IsNullOrEmpty(symbolKind)) args.Append($" --symbol-kind {symbolKind}");

        AddAdditionalOptions(args, additionalOptions);
        return args.ToString();
    }

    private string BuildFormatArgs(string targetPath, Dictionary<string, string>? additionalOptions)
    {
        var args = new StringBuilder();
        args.Append($"\"{targetPath}\"");

        AddAdditionalOptions(args, additionalOptions);
        return args.ToString();
    }

    private string BuildSpellCheckArgs(
        string targetPath,
        string[]? scope,
        Dictionary<string, string>? additionalOptions)
    {
        var args = new StringBuilder();
        args.Append($"\"{targetPath}\"");

        if (scope?.Any() == true)
            foreach (var item in scope)
                args.Append($" --scope {item}");

        AddAdditionalOptions(args, additionalOptions);
        return args.ToString();
    }

    private string BuildCountLinesArgs(string targetPath, Dictionary<string, string>? additionalOptions)
    {
        var args = new StringBuilder();
        args.Append($"\"{targetPath}\"");

        AddAdditionalOptions(args, additionalOptions);
        return args.ToString();
    }

    private void AddAdditionalOptions(StringBuilder args, Dictionary<string, string>? additionalOptions)
    {
        if (additionalOptions?.Any() == true)
            foreach (var kvp in additionalOptions)
                args.Append($" --{kvp.Key} {kvp.Value}");
    }

    private RoslynatorAnalysisResult ParseAnalysisOutput(string output, string error, int exitCode)
    {
        var result = new RoslynatorAnalysisResult
        {
            Success = exitCode == 0 || exitCode == 1, // 1 means issues found
            ErrorMessage = exitCode > 1 ? error : string.Empty,
            Metadata = new RoslynatorMetadata
            {
                OutputFormat = _settings.OutputFormat
            }
        };

        try
        {
            if (_settings.OutputFormat.Equals("xml", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(output))
                ParseXmlDiagnostics(output, result);
            else
                ParseTextDiagnostics(output, result);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Failed to parse analysis output");
            result.ErrorMessage = $"Failed to parse output: {ex.Message}";
        }

        return result;
    }

    private void ParseXmlDiagnostics(string xml, RoslynatorAnalysisResult result)
    {
        var xmlDoc = new XmlDocument();
        xmlDoc.LoadXml(xml);

        var diagnostics = xmlDoc.SelectNodes("//Diagnostic");
        if (diagnostics != null)
            foreach (XmlNode diagnostic in diagnostics)
            {
                var diag = new RoslynatorDiagnostic
                {
                    Id = GetXmlNodeAttribute(diagnostic, "Id") ?? string.Empty,
                    Severity = GetXmlNodeAttribute(diagnostic, "Severity") ?? string.Empty,
                    Message = diagnostic.InnerText?.Trim() ?? string.Empty,
                    FilePath = GetXmlNodeAttribute(diagnostic, "FilePath") ?? string.Empty,
                    LineNumber = ParseInt(GetXmlNodeAttribute(diagnostic, "LineNumber")),
                    ColumnNumber = ParseInt(GetXmlNodeAttribute(diagnostic, "ColumnNumber")),
                    Category = GetXmlNodeAttribute(diagnostic, "Category") ?? string.Empty,
                    IsEffective = ParseBool(GetXmlNodeAttribute(diagnostic, "IsEffective"))
                };

                result.Diagnostics.Add(diag);
            }
    }

    private void ParseTextDiagnostics(string text, RoslynatorAnalysisResult result)
    {
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
            // Parse text format diagnostics (simplified)
            if (line.Contains('(') && line.Contains(')'))
            {
                var parts = line.Split(new[] { '(', ')' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    var location = parts[1].Split(',');
                    if (location.Length >= 2)
                    {
                        var diagnostic = new RoslynatorDiagnostic
                        {
                            FilePath = parts[0].Trim(),
                            LineNumber = ParseInt(location[0]),
                            ColumnNumber = ParseInt(location[1]),
                            Message = parts.Length > 2 ? parts[2].Trim() : string.Empty
                        };
                        result.Diagnostics.Add(diagnostic);
                    }
                }
            }
    }

    private RoslynatorAnalysisResult ParseFixOutput(string output, string error, int exitCode)
    {
        var result = new RoslynatorAnalysisResult
        {
            Success = exitCode == 0,
            ErrorMessage = exitCode != 0 ? error : string.Empty,
            Metadata = new RoslynatorMetadata
            {
                OutputFormat = "text"
            }
        };

        // Parse fix output to determine what was fixed
        if (!string.IsNullOrWhiteSpace(output))
        {
            var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
                if (line.Contains("Fixed") || line.Contains("fix"))
                    // Simple parsing for fix confirmation
                    result.AdditionalData["FixResult"] = line.Trim();
        }

        return result;
    }

    private RoslynatorAnalysisResult ParseSymbolsOutput(string output, string error, int exitCode)
    {
        var result = new RoslynatorAnalysisResult
        {
            Success = exitCode == 0,
            ErrorMessage = exitCode != 0 ? error : string.Empty,
            Metadata = new RoslynatorMetadata
            {
                OutputFormat = "text"
            }
        };

        // Parse symbol output
        if (!string.IsNullOrWhiteSpace(output))
        {
            var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                var symbol = ParseSymbolLine(line);
                if (symbol != null) result.Symbols.Add(symbol);
            }
        }

        return result;
    }

    private RoslynatorSymbol? ParseSymbolLine(string line)
    {
        // Simple parsing - will need to be enhanced based on actual output format
        var trimmedLine = line.Trim();
        if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith("---"))
            return null;

        var parts = trimmedLine.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return null;

        var symbol = new RoslynatorSymbol
        {
            Name = parts[0],
            Kind = parts.Length > 1 ? parts[1] : "Unknown"
        };

        return symbol;
    }

    private RoslynatorAnalysisResult ParseSimpleOutput(string output, string error, int exitCode)
    {
        return new RoslynatorAnalysisResult
        {
            Success = exitCode == 0,
            ErrorMessage = exitCode != 0 ? error : string.Empty,
            Metadata = new RoslynatorMetadata
            {
                OutputFormat = "text"
            },
            AdditionalData = new Dictionary<string, object>
            {
                ["Output"] = output?.Trim() ?? string.Empty
            }
        };
    }

    private string FindProjectRoot(string startDirectory)
    {
        var directory = new DirectoryInfo(startDirectory);

        // Walk up the directory tree looking for .sln files
        while (directory != null)
        {
            if (directory.GetFiles("*.sln").Any()) return directory.FullName;
            directory = directory.Parent;
        }

        // If no .sln found, return the original directory
        return startDirectory;
    }

    private RoslynatorAnalysisResult ParseCountOutput(string output, string error, int exitCode, bool logicalLines)
    {
        var result = new RoslynatorAnalysisResult
        {
            Success = exitCode == 0,
            ErrorMessage = exitCode != 0 ? error : string.Empty,
            Metadata = new RoslynatorMetadata
            {
                OutputFormat = "text"
            }
        };

        if (!string.IsNullOrWhiteSpace(output))
        {
            var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
                if (line.Contains("Total") && line.Contains(":"))
                {
                    var parts = line.Split(':');
                    if (parts.Length == 2 && int.TryParse(parts[1].Trim(), out var count))
                        result.AdditionalData[logicalLines ? "LogicalLines" : "PhysicalLines"] = count;
                }
        }

        return result;
    }

    private string? GetXmlNodeAttribute(XmlNode node, string attributeName)
    {
        return node.Attributes?[attributeName]?.Value;
    }

    private int ParseInt(string? value)
    {
        return int.TryParse(value, out var result) ? result : 0;
    }

    private bool ParseBool(string? value)
    {
        return bool.TryParse(value, out var result) && result;
    }

    private record ProcessResult
    {
        public string Output { get; init; } = string.Empty;
        public string Error { get; init; } = string.Empty;
        public int ExitCode { get; init; }
    }
}