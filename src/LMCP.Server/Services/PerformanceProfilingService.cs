using Microsoft.Extensions.Logging;
using LMCP.Core.Models.Roslynator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.RegularExpressions;

namespace LMCP.Server.Services;

/// <summary>
/// Service for analyzing code performance and identifying bottlenecks
/// </summary>
public class PerformanceProfilingService : IPerformanceProfilingService
{
    private readonly ILogger<PerformanceProfilingService> _logger;

    public PerformanceProfilingService(ILogger<PerformanceProfilingService> logger)
    {
        _logger = logger;
    }

    public async Task<PerformanceProfilingResult> ProfilePerformanceAsync(ProfilePerformanceOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("🔍 Starting performance profiling for {Patterns}", string.Join(", ", options.IncludePatterns));

        try
        {
            var result = new PerformanceProfilingResult
            {
                Success = true,
                TargetPath = string.Join(", ", options.IncludePatterns),
                Issues = new List<PerformanceIssue>(),
                Summary = new PerformanceSummary(),
                Recommendations = new List<Recommendation>()
            };

            // Get files to analyze
            var filesToAnalyze = GetFilesToAnalyze(options);
            result.Summary.TotalFilesAnalyzed = filesToAnalyze.Count;

            foreach (var file in filesToAnalyze)
            {
                var issues = await AnalyzeFilePerformanceAsync(file, options);
                result.Issues.AddRange(issues);
            }

            // Update summary
            UpdateSummary(result.Summary, result.Issues);

            // Generate recommendations
            result.Recommendations = GenerateRecommendations(result.Issues);

            result.ExecutionTime = stopwatch.Elapsed;
            _logger.LogInformation("✅ Performance profiling completed: {IssueCount} issues found in {FileCount} files",
                result.Issues.Count, result.Summary.FilesWithIssues);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error during performance profiling");
            return new PerformanceProfilingResult
            {
                Success = false,
                TargetPath = string.Join(", ", options.IncludePatterns),
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<PerformanceHotspotAnalysisResult> AnalyzeHotspotsAsync(AnalyzeHotspotsOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("🔍 Starting hotspot analysis");

        try
        {
            var result = new PerformanceHotspotAnalysisResult
            {
                Success = true,
                TargetPath = options.TargetPath,
                Hotspots = new List<PerformanceHotspot>(),
                Summary = new PerformanceHotspotSummary(),
                ExecutionTime = TimeSpan.Zero
            };

            // First, get performance profiling results
            var profileOptions = new ProfilePerformanceOptions
            {
                IncludePatterns = new List<string> { "*.cs" },
                ExcludePatterns = new List<string> { "*/bin/*", "*/obj/*", "*/Test*" },
                EnabledRules = options.FocusRules.Any() ? options.FocusRules : Enum.GetValues<PerformanceRule>().ToList(),
                IncludeAsyncAnalysis = true,
                IncludeMemoryAnalysis = true,
                MaxIssuesPerFile = 100
            };

            var profileResult = await ProfilePerformanceAsync(profileOptions);

            // Analyze hotspots from the results
            var hotspots = IdentifyHotspots(profileResult.Issues, options.TopCount);
            result.Hotspots = hotspots;

            // Update summary
            result.Summary.TotalHotspots = hotspots.Count;
            result.Summary.HighRiskHotspots = hotspots.Count(h => h.RiskLevel == "High" || h.RiskLevel == "Critical");
            result.Summary.CriticalHotspots = hotspots.Count(h => h.RiskLevel == "Critical");
            result.Summary.AverageRiskScore = hotspots.Any() ? hotspots.Average(h => h.RiskScore) : 0;
            result.Summary.HotspotsByRiskLevel = hotspots.GroupBy(h => h.RiskLevel)
                .ToDictionary(g => g.Key, g => g.Count());

            result.ExecutionTime = stopwatch.Elapsed;
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error during hotspot analysis");
            return new PerformanceHotspotAnalysisResult
            {
                Success = false,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<PatternsAnalysisResult> AnalyzePatternsAsync(PerformanceAnalyzePatternsOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("🔍 Starting pattern analysis");

        try
        {
            var result = new PatternsAnalysisResult
            {
                Success = true,
                Matches = new List<PatternMatch>(),
                PatternStats = new Dictionary<string, int>()
            };

            var allPatterns = GetPerformancePatterns(options);

            // Create scan options for analysis
            var defaultPatterns = new List<string> { "*.cs", "*.js", "*.ts", "*.json", "*.xml", "*.config", "*.env" };

            // If target path is a directory, prepend it to patterns
            var targetPath = options.TargetPath;
            if (Directory.Exists(targetPath) && !targetPath.EndsWith("/"))
                targetPath += "/";
            var includePatterns = Directory.Exists(targetPath)
                ? defaultPatterns.Select(p => targetPath + p).ToList()
                : defaultPatterns;

            var scanOptions = new ProfilePerformanceOptions
            {
                IncludePatterns = includePatterns,
                ExcludePatterns = new List<string> { "*/bin/*", "*/obj/*", "*/node_modules/*" },
                EnabledRules = options.FocusRules.Any() ? options.FocusRules : Enum.GetValues<PerformanceRule>().ToList(),
                IncludeAsyncAnalysis = false, // Don't check entropy for pattern analysis
                IncludeMemoryAnalysis = false,
                MaxIssuesPerFile = 100
            };

            // Get files to analyze
            var filesToAnalyze = GetFilesToAnalyze(scanOptions);
            _logger.LogDebug("Found {Count} files for pattern analysis", filesToAnalyze.Count);

            var patternMatchCounts = new Dictionary<string, (int count, List<string> examples)>();

            foreach (var file in filesToAnalyze)
            {
                await AnalyzeFilePatternsAsync(file, allPatterns, patternMatchCounts);
            }

            // Build results
            foreach (var (rule, patterns) in allPatterns)
            {
                foreach (var regex in patterns)
                {
                    var patternKey = regex.ToString();
                    var (count, examples) = patternMatchCounts.GetValueOrDefault(patternKey, (0, new List<string>()));

                    var match = new PatternMatch
                    {
                        Pattern = patternKey,
                        Type = SecretType.ApiKey, // Dummy value for compatibility
                        Matches = count,
                        Examples = examples.Take(3).ToList() // Limit examples
                    };

                    result.Matches.Add(match);
                    result.PatternStats[patternKey] = count;
                }
            }

            _logger.LogInformation("✅ Pattern analysis completed: {MatchCount} total matches found", result.Matches.Sum(m => m.Matches));
            result.ExecutionTime = stopwatch.Elapsed;
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error during pattern analysis");
            return new PatternsAnalysisResult
            {
                Success = false,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<PerformanceReportResult> GenerateReportAsync(GeneratePerformanceReportOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("📋 Generating performance report in {Format} format", options.Format);

        try
        {
            // Perform profiling to generate report data
            var defaultPatterns = new List<string> { "*.cs", "*.js", "*.ts", "*.json", "*.xml", "*.config", "*.env" };

            // If target path is a directory, prepend it to patterns
            var targetPath = options.TargetPath;
            if (Directory.Exists(targetPath) && !targetPath.EndsWith("/"))
                targetPath += "/";
            var includePatterns = Directory.Exists(targetPath)
                ? defaultPatterns.Select(p => targetPath + p).ToList()
                : defaultPatterns;

            var profileOptions = new ProfilePerformanceOptions
            {
                IncludePatterns = includePatterns,
                ExcludePatterns = new List<string> { "*/bin/*", "*/obj/*", "*/Test*" },
                EnabledRules = Enum.GetValues<PerformanceRule>().ToList(),
                IncludeAsyncAnalysis = true,
                IncludeMemoryAnalysis = true,
                MaxIssuesPerFile = 100
            };

            var profilingResult = await ProfilePerformanceAsync(profileOptions);

            string reportContent;
            switch (options.Format.ToLower())
            {
                case "json":
                    reportContent = System.Text.Json.JsonSerializer.Serialize(profilingResult, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                    break;
                case "html":
                    reportContent = GenerateHtmlReport(profilingResult);
                    break;
                default:
                    reportContent = GenerateTextReport(profilingResult);
                    break;
            }

            var result = new PerformanceReportResult
            {
                Success = profilingResult.Success,
                Format = options.Format,
                ReportContent = reportContent,
                ProfilingData = profilingResult,
                ExecutionTime = stopwatch.Elapsed
            };

            _logger.LogInformation("✅ Report generation completed: {Format} format, {Size} chars", options.Format, reportContent.Length);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error generating report");
            return new PerformanceReportResult
            {
                Success = false,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    private List<string> GetFilesToAnalyze(ProfilePerformanceOptions options)
    {
        var files = new List<string>();

        foreach (var pattern in options.IncludePatterns)
        {
            try
            {
                if (pattern.Contains("*"))
                {
                    var directory = ".";
                    var searchPattern = pattern;
                    if (pattern.Contains("/"))
                    {
                        var parts = pattern.Split('/');
                        directory = string.Join("/", parts.Take(parts.Length - 1));
                        searchPattern = parts.Last();
                    }

                    if (Directory.Exists(directory))
                    {
                        var foundFiles = Directory.GetFiles(directory, searchPattern, SearchOption.TopDirectoryOnly)
                            .Where(f => !options.ExcludePatterns.Any(p => IsExcluded(f, p)))
                            .ToList();
                        files.AddRange(foundFiles);
                    }
                }
                else
                {
                    if (File.Exists(pattern) && !options.ExcludePatterns.Any(p => IsExcluded(pattern, p)))
                    {
                        files.Add(pattern);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error scanning pattern {Pattern}", pattern);
            }
        }

        return files.Distinct().ToList();
    }

    private bool IsExcluded(string filePath, string excludePattern)
    {
        return filePath.Contains(excludePattern.TrimStart('*').TrimEnd('*'));
    }

    private bool IsBinaryFile(string filePath)
    {
        try
        {
            var buffer = new byte[512];
            using var fs = File.OpenRead(filePath);
            var bytesRead = fs.Read(buffer, 0, buffer.Length);

            // Check for null bytes (common in binary files)
            for (int i = 0; i < bytesRead; i++)
            {
                if (buffer[i] == 0)
                    return true;
            }
            return false;
        }
        catch
        {
            return true; // If can't read, assume binary
        }
    }

    private async Task<List<PerformanceIssue>> AnalyzeFilePerformanceAsync(string filePath, ProfilePerformanceOptions options)
    {
        var issues = new List<PerformanceIssue>();

        try
        {
            var content = await File.ReadAllTextAsync(filePath);
            var tree = CSharpSyntaxTree.ParseText(content);
            var root = tree.GetRoot();

            // Analyze different performance rules
            if (options.EnabledRules.Contains(PerformanceRule.StringConcatenationInLoop))
                issues.AddRange(AnalyzeStringConcatenationInLoops(root, filePath));

            if (options.EnabledRules.Contains(PerformanceRule.LINQMultipleEnumeration))
                issues.AddRange(AnalyzeLINQMultipleEnumeration(root, filePath));

            if (options.EnabledRules.Contains(PerformanceRule.BoxingAllocation))
                issues.AddRange(AnalyzeBoxingAllocations(root, filePath));

            if (options.EnabledRules.Contains(PerformanceRule.AsyncVoidMethod))
                issues.AddRange(AnalyzeAsyncVoidMethods(root, filePath));

            if (options.EnabledRules.Contains(PerformanceRule.InefficientLoop))
                issues.AddRange(AnalyzeInefficientLoops(root, filePath));

            if (options.EnabledRules.Contains(PerformanceRule.RegexCompilation))
                issues.AddRange(AnalyzeRegexCompilation(root, filePath));

            if (options.EnabledRules.Contains(PerformanceRule.CollectionModificationDuringIteration))
                issues.AddRange(AnalyzeCollectionModificationDuringIteration(root, filePath));

            // Limit issues per file
            return issues.Take(options.MaxIssuesPerFile).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error analyzing file {FilePath}", filePath);
            return issues;
        }
    }

    private List<PerformanceIssue> AnalyzeStringConcatenationInLoops(SyntaxNode root, string filePath)
    {
        var issues = new List<PerformanceIssue>();

        var forLoops = root.DescendantNodes().OfType<ForStatementSyntax>();
        var foreachLoops = root.DescendantNodes().OfType<ForEachStatementSyntax>();
        var whileLoops = root.DescendantNodes().OfType<WhileStatementSyntax>();
        var doWhileLoops = root.DescendantNodes().OfType<DoStatementSyntax>();

        var loops = forLoops.Cast<StatementSyntax>()
            .Concat(foreachLoops)
            .Concat(whileLoops)
            .Concat(doWhileLoops);

        foreach (var loop in loops)
        {
            var assignments = loop.DescendantNodes().OfType<AssignmentExpressionSyntax>()
                .Where(a => a.OperatorToken.Text == "+=" || a.OperatorToken.Text == "=");

            foreach (var assignment in assignments)
            {
                if (assignment.Left is IdentifierNameSyntax identifier &&
                    assignment.Right.ToString().Contains("\""))
                {
                    var lineNumber = assignment.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    issues.Add(new PerformanceIssue
                    {
                        FilePath = filePath,
                        LineNumber = lineNumber,
                        StartColumn = assignment.Span.Start,
                        EndColumn = assignment.Span.End,
                        Rule = PerformanceRule.StringConcatenationInLoop,
                        Severity = PerformanceSeverity.Medium,
                        Title = "String concatenation in loop",
                        Description = "String concatenation using += in a loop creates new string objects on each iteration, leading to O(n²) performance.",
                        CodeSnippet = assignment.ToString(),
                        Suggestion = "Use StringBuilder for string concatenation in loops.",
                        Category = "String Operations",
                        EstimatedImpact = 7.0
                    });
                }
            }
        }

        return issues;
    }

    private List<PerformanceIssue> AnalyzeLINQMultipleEnumeration(SyntaxNode root, string filePath)
    {
        var issues = new List<PerformanceIssue>();

        var linqMethods = new[] { "Where", "Select", "OrderBy", "GroupBy", "Distinct", "ToList", "ToArray" };
        var methodCalls = root.DescendantNodes().OfType<InvocationExpressionSyntax>();

        var linqExpressions = new Dictionary<string, List<InvocationExpressionSyntax>>();

        foreach (var call in methodCalls)
        {
            if (call.Expression is MemberAccessExpressionSyntax member &&
                linqMethods.Contains(member.Name.Identifier.Text))
            {
                var key = call.ToString();
                if (!linqExpressions.ContainsKey(key))
                    linqExpressions[key] = new List<InvocationExpressionSyntax>();
                linqExpressions[key].Add(call);
            }
        }

        foreach (var kvp in linqExpressions)
        {
            if (kvp.Value.Count > 1)
            {
                var firstCall = kvp.Value.First();
                var lineNumber = firstCall.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                issues.Add(new PerformanceIssue
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    StartColumn = firstCall.Span.Start,
                    EndColumn = firstCall.Span.End,
                    Rule = PerformanceRule.LINQMultipleEnumeration,
                    Severity = PerformanceSeverity.Medium,
                    Title = "LINQ multiple enumeration",
                    Description = $"LINQ expression is enumerated {kvp.Value.Count} times. Consider materializing with ToList() or ToArray().",
                    CodeSnippet = firstCall.ToString(),
                    Suggestion = "Materialize LINQ expressions that are used multiple times.",
                    Category = "LINQ Usage",
                    EstimatedImpact = 6.0
                });
            }
        }

        return issues;
    }

    private List<PerformanceIssue> AnalyzeBoxingAllocations(SyntaxNode root, string filePath)
    {
        var issues = new List<PerformanceIssue>();

        var invocations = root.DescendantNodes().OfType<InvocationExpressionSyntax>();

        foreach (var invocation in invocations)
        {
            if (invocation.Expression is MemberAccessExpressionSyntax member &&
                member.Name.Identifier.Text == "ToString" &&
                invocation.ArgumentList.Arguments.Count == 0)
            {
                var lineNumber = invocation.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                issues.Add(new PerformanceIssue
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    StartColumn = invocation.Span.Start,
                    EndColumn = invocation.Span.End,
                    Rule = PerformanceRule.UnnecessaryToString,
                    Severity = PerformanceSeverity.Low,
                    Title = "Unnecessary ToString() call",
                    Description = "Calling ToString() on strings is unnecessary and may cause boxing.",
                    CodeSnippet = invocation.ToString(),
                    Suggestion = "Remove unnecessary ToString() calls.",
                    Category = "String Operations",
                    EstimatedImpact = 2.0
                });
            }
        }

        return issues;
    }

    private List<PerformanceIssue> AnalyzeAsyncVoidMethods(SyntaxNode root, string filePath)
    {
        var issues = new List<PerformanceIssue>();

        var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>();

        foreach (var method in methods)
        {
            if (method.Modifiers.Any(m => m.Text == "async") &&
                method.ReturnType.ToString() == "void")
            {
                var lineNumber = method.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                issues.Add(new PerformanceIssue
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    StartColumn = method.Span.Start,
                    EndColumn = method.ReturnType.Span.End,
                    Rule = PerformanceRule.AsyncVoidMethod,
                    Severity = PerformanceSeverity.High,
                    Title = "Async void method",
                    Description = "Async void methods can cause application crashes if exceptions occur and are harder to test.",
                    CodeSnippet = method.Identifier.Text,
                    Suggestion = "Use async Task instead of async void.",
                    Category = "Async Programming",
                    EstimatedImpact = 8.0
                });
            }
        }

        return issues;
    }

    private List<PerformanceIssue> AnalyzeInefficientLoops(SyntaxNode root, string filePath)
    {
        var issues = new List<PerformanceIssue>();

        var forLoops = root.DescendantNodes().OfType<ForStatementSyntax>();
        var foreachLoops = root.DescendantNodes().OfType<ForEachStatementSyntax>();

        foreach (var loop in forLoops)
        {
            var methodCalls = loop.DescendantNodes().OfType<InvocationExpressionSyntax>();
            foreach (var call in methodCalls)
            {
                var lineNumber = call.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                issues.Add(new PerformanceIssue
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    StartColumn = call.Span.Start,
                    EndColumn = call.Span.End,
                    Rule = PerformanceRule.InefficientLoop,
                    Severity = PerformanceSeverity.Medium,
                    Title = "Method call in loop",
                    Description = "Method calls inside loops can be expensive. Consider moving outside the loop if possible.",
                    CodeSnippet = call.ToString(),
                    Suggestion = "Cache method results outside loops when possible.",
                    Category = "Loop Optimization",
                    EstimatedImpact = 5.0
                });
            }
        }

        return issues;
    }

    private List<PerformanceIssue> AnalyzeRegexCompilation(SyntaxNode root, string filePath)
    {
        var issues = new List<PerformanceIssue>();

        var objectCreations = root.DescendantNodes().OfType<ObjectCreationExpressionSyntax>();

        foreach (var creation in objectCreations)
        {
            if (creation.Type.ToString() == "Regex")
            {
                var lineNumber = creation.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                issues.Add(new PerformanceIssue
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    StartColumn = creation.Span.Start,
                    EndColumn = creation.Span.End,
                    Rule = PerformanceRule.RegexCompilation,
                    Severity = PerformanceSeverity.Medium,
                    Title = "Regex instantiation in loop",
                    Description = "Creating Regex objects inside loops can be expensive. Use RegexOptions.Compiled or static Regex instances.",
                    CodeSnippet = creation.ToString(),
                    Suggestion = "Use static Regex instances or RegexOptions.Compiled.",
                    Category = "Regular Expressions",
                    EstimatedImpact = 6.0
                });
            }
        }

        return issues;
    }

    private List<PerformanceIssue> AnalyzeCollectionModificationDuringIteration(SyntaxNode root, string filePath)
    {
        var issues = new List<PerformanceIssue>();

        var foreachLoops = root.DescendantNodes().OfType<ForEachStatementSyntax>();

        foreach (var loop in foreachLoops)
        {
            var modifications = loop.DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Where(i => i.Expression.ToString().Contains("Add") ||
                           i.Expression.ToString().Contains("Remove") ||
                           i.Expression.ToString().Contains("Insert") ||
                           i.Expression.ToString().Contains("Clear"));

            foreach (var mod in modifications)
            {
                var lineNumber = mod.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                issues.Add(new PerformanceIssue
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    StartColumn = mod.Span.Start,
                    EndColumn = mod.Span.End,
                    Rule = PerformanceRule.CollectionModificationDuringIteration,
                    Severity = PerformanceSeverity.High,
                    Title = "Collection modification during iteration",
                    Description = "Modifying a collection while iterating over it can cause exceptions or unexpected behavior.",
                    CodeSnippet = mod.ToString(),
                    Suggestion = "Use a copy of the collection or iterate differently.",
                    Category = "Collections",
                    EstimatedImpact = 9.0
                });
            }
        }

        return issues;
    }

    private void UpdateSummary(PerformanceSummary summary, List<PerformanceIssue> issues)
    {
        summary.TotalIssues = issues.Count;
        summary.FilesWithIssues = issues.Select(i => i.FilePath).Distinct().Count();
        summary.CriticalIssues = issues.Count(i => i.Severity == PerformanceSeverity.Critical);
        summary.AverageIssuesPerFile = summary.FilesWithIssues > 0 ? (double)summary.TotalIssues / summary.FilesWithIssues : 0;

        foreach (var issue in issues)
        {
            if (!summary.IssuesByRule.ContainsKey(issue.Rule))
                summary.IssuesByRule[issue.Rule] = 0;
            summary.IssuesByRule[issue.Rule]++;

            if (!summary.IssuesBySeverity.ContainsKey(issue.Severity))
                summary.IssuesBySeverity[issue.Severity] = 0;
            summary.IssuesBySeverity[issue.Severity]++;

            if (!summary.IssuesByCategory.ContainsKey(issue.Category))
                summary.IssuesByCategory[issue.Category] = 0;
            summary.IssuesByCategory[issue.Category]++;
        }
    }

    private List<Recommendation> GenerateRecommendations(List<PerformanceIssue> issues)
    {
        var recommendations = new List<Recommendation>();

        if (issues.Any(i => i.Rule == PerformanceRule.StringConcatenationInLoop))
        {
            recommendations.Add(new Recommendation
            {
                Priority = "high",
                Action = "Replace string concatenation in loops with StringBuilder",
                ExpectedBenefit = "Dramatic performance improvement for string-heavy operations",
                Effort = "medium"
            });
        }

        if (issues.Any(i => i.Rule == PerformanceRule.AsyncVoidMethod))
        {
            recommendations.Add(new Recommendation
            {
                Priority = "high",
                Action = "Replace async void methods with async Task",
                ExpectedBenefit = "Better exception handling and testability",
                Effort = "low"
            });
        }

        if (issues.Any(i => i.Rule == PerformanceRule.LINQMultipleEnumeration))
        {
            recommendations.Add(new Recommendation
            {
                Priority = "medium",
                Action = "Materialize LINQ expressions that are used multiple times",
                ExpectedBenefit = "Reduced CPU usage and memory allocations",
                Effort = "low"
            });
        }

        if (issues.Count(i => i.Severity == PerformanceSeverity.Critical) > 5)
        {
            recommendations.Add(new Recommendation
            {
                Priority = "critical",
                Action = "Implement comprehensive performance profiling in CI/CD pipeline",
                ExpectedBenefit = "Catch performance issues before they reach production",
                Effort = "high"
            });
        }

        return recommendations;
    }

    private List<PerformanceHotspot> IdentifyHotspots(List<PerformanceIssue> issues, int topCount)
    {
        var fileGroups = issues.GroupBy(i => i.FilePath);

        var hotspots = new List<PerformanceHotspot>();

        foreach (var group in fileGroups)
        {
            var fileIssues = group.ToList();
            var highestSeverity = fileIssues.Max(i => i.Severity);
            var riskScore = CalculateRiskScore(fileIssues);

            hotspots.Add(new PerformanceHotspot
            {
                FilePath = group.Key,
                PrimaryRule = fileIssues.GroupBy(i => i.Rule)
                    .OrderByDescending(g => g.Count())
                    .First().Key,
                IssueCount = fileIssues.Count,
                HighestSeverity = highestSeverity,
                RiskScore = riskScore,
                TopIssues = fileIssues.OrderByDescending(i => (int)i.Severity)
                    .Take(3)
                    .Select(i => i.Title)
                    .ToList(),
                RiskLevel = GetRiskLevel(riskScore, highestSeverity)
            });
        }

        return hotspots.OrderByDescending(h => h.RiskScore)
            .Take(topCount)
            .ToList();
    }

    private double CalculateRiskScore(List<PerformanceIssue> issues)
    {
        double score = 0;
        foreach (var issue in issues)
        {
            var severityMultiplier = issue.Severity switch
            {
                PerformanceSeverity.Low => 1,
                PerformanceSeverity.Medium => 2,
                PerformanceSeverity.High => 3,
                PerformanceSeverity.Critical => 5,
                _ => 1
            };
            score += issue.EstimatedImpact * severityMultiplier;
        }
        return Math.Min(score, 100);
    }

    private string GetRiskLevel(double riskScore, PerformanceSeverity highestSeverity)
    {
        if (highestSeverity == PerformanceSeverity.Critical || riskScore > 80)
            return "Critical";
        if (highestSeverity == PerformanceSeverity.High || riskScore > 60)
            return "High";
        if (highestSeverity == PerformanceSeverity.Medium || riskScore > 30)
            return "Medium";
        return "Low";
    }

    private string GenerateHtmlReport(PerformanceProfilingResult result)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html><head><title>Performance Profiling Report</title></head><body>");
        sb.AppendLine($"<h1>Performance Profiling Report</h1>");
        sb.AppendLine($"<p>Total Issues: {result.Issues.Count}</p>");
        sb.AppendLine("<h2>Issues by Category</h2><ul>");
        foreach (var category in result.Summary.IssuesByCategory)
        {
            sb.AppendLine($"<li>{category.Key}: {category.Value}</li>");
        }
        sb.AppendLine("</ul></body></html>");
        return sb.ToString();
    }

    private string GenerateTextReport(PerformanceProfilingResult result)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Performance Profiling Report");
        sb.AppendLine("============================");
        sb.AppendLine();
        sb.AppendLine($"Summary:");
        sb.AppendLine($"- Total files analyzed: {result.Summary.TotalFilesAnalyzed}");
        sb.AppendLine($"- Total issues: {result.Summary.TotalIssues}");
        sb.AppendLine($"- Critical issues: {result.Summary.CriticalIssues}");
        sb.AppendLine();
        sb.AppendLine("Issues by rule:");
        foreach (var rule in result.Summary.IssuesByRule)
        {
            sb.AppendLine($"- {rule.Key}: {rule.Value}");
        }
        sb.AppendLine();
        sb.AppendLine("Top Issues:");
        foreach (var issue in result.Issues.OrderByDescending(i => (int)i.Severity).Take(10))
        {
            sb.AppendLine($"- {issue.FilePath}:{issue.LineNumber} [{issue.Severity}] {issue.Title}");
            sb.AppendLine($"  {issue.Description}");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private Dictionary<PerformanceRule, List<Regex>> GetPerformancePatterns(PerformanceAnalyzePatternsOptions options)
    {
        var patterns = new Dictionary<PerformanceRule, List<Regex>>();

        if (options.UseBuiltInPatterns)
        {
            patterns = new Dictionary<PerformanceRule, List<Regex>>
            {
                [PerformanceRule.StringConcatenationInLoop] = new List<Regex>
                {
                    new Regex(@"result\s*\+=\s*.*\+.*", RegexOptions.IgnoreCase)
                },
                [PerformanceRule.AsyncVoidMethod] = new List<Regex>
                {
                    new Regex(@"async\s+void\s+\w+", RegexOptions.IgnoreCase)
                },
                [PerformanceRule.LINQMultipleEnumeration] = new List<Regex>
                {
                    new Regex(@"\.Where\(|Select\(|OrderBy\(|GroupBy\(|Distinct\(", RegexOptions.IgnoreCase)
                },
                [PerformanceRule.BoxingAllocation] = new List<Regex>
                {
                    new Regex(@"\.ToString\(\)", RegexOptions.IgnoreCase)
                }
            };
        }

        if (options.CustomPatterns.Any())
        {
            if (!patterns.ContainsKey(PerformanceRule.InefficientLoop))
                patterns[PerformanceRule.InefficientLoop] = new List<Regex>();

            foreach (var pattern in options.CustomPatterns)
            {
                try
                {
                    patterns[PerformanceRule.InefficientLoop].Add(new Regex(pattern, RegexOptions.IgnoreCase));
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Invalid custom pattern: {Pattern}", pattern);
                }
            }
        }

        if (options.FocusRules.Any())
        {
            var filtered = new Dictionary<PerformanceRule, List<Regex>>();
            foreach (var rule in options.FocusRules)
            {
                if (patterns.TryGetValue(rule, out var rulePatterns))
                    filtered[rule] = rulePatterns;
            }
            return filtered;
        }

        return patterns;
    }

    private async Task AnalyzeFilePatternsAsync(string filePath, Dictionary<PerformanceRule, List<Regex>> patterns, Dictionary<string, (int, List<string>)> patternMatchCounts)
    {
        try
        {
            if (IsBinaryFile(filePath))
                return;

            var content = await File.ReadAllTextAsync(filePath);

            foreach (var (rule, regexes) in patterns)
            {
                foreach (var regex in regexes)
                {
                    var patternKey = regex.ToString();
                    var matches = regex.Matches(content);

                    if (matches.Count > 0)
                    {
                        if (!patternMatchCounts.ContainsKey(patternKey))
                            patternMatchCounts[patternKey] = (0, new List<string>());

                        var (count, examples) = patternMatchCounts[patternKey];
                        count += matches.Count;

                        // Add examples
                        foreach (Match match in matches)
                        {
                            if (examples.Count < 5) // Limit examples per pattern
                            {
                                examples.Add(match.Value.Length > 50 ? match.Value.Substring(0, 50) + "..." : match.Value);
                            }
                        }

                        patternMatchCounts[patternKey] = (count, examples);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error analyzing patterns in file {FilePath}", filePath);
        }
    }
}