using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using LMCP.Core.Models.Roslynator;

namespace LMCP.Server.Services;

/// <summary>
/// Service for analyzing code complexity metrics using Roslyn
/// </summary>
public class CodeComplexityService : ICodeComplexityService
{
    private readonly ILogger<CodeComplexityService> _logger;

    public CodeComplexityService(ILogger<CodeComplexityService> logger)
    {
        _logger = logger;
    }

    public async Task<ComplexityAnalysisResult> AnalyzeComplexityAsync(string filePath, ComplexityOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("🔍 Starting complexity analysis for {FilePath}", filePath);

        try
        {
            if (!File.Exists(filePath))
            {
                return new ComplexityAnalysisResult
                {
                    Success = false,
                    TargetPath = filePath,
                    ExecutionTime = stopwatch.Elapsed
                };
            }

            var code = await File.ReadAllTextAsync(filePath);
            var tree = CSharpSyntaxTree.ParseText(code);
            var root = tree.GetRoot();

            var methods = root.DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .ToList();

            var result = new ComplexityAnalysisResult
            {
                Success = true,
                TargetPath = filePath,
                Methods = new List<MethodComplexity>(),
                Summary = new ComplexitySummary()
            };

            foreach (var method in methods)
            {
                var complexity = AnalyzeMethodComplexity(method, options);
                result.Methods.Add(complexity);
            }

            result.Summary = CalculateSummary(result.Methods, options.Threshold);
            result.Recommendations = GenerateRecommendations(result.Methods, result.Summary);

            result.ExecutionTime = stopwatch.Elapsed;
            _logger.LogInformation("✅ Complexity analysis completed for {FilePath} in {ElapsedMs}ms",
                filePath, stopwatch.ElapsedMilliseconds);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Complexity analysis failed for {FilePath}", filePath);
            return new ComplexityAnalysisResult
            {
                Success = false,
                TargetPath = filePath,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public Task<MaintainabilityAnalysisResult> CalculateMaintainabilityAsync(string projectPath, MaintainabilityOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("📊 Starting maintainability analysis for {ProjectPath}", projectPath);

        try
        {
            // For now, return a basic result. This would be expanded to analyze entire projects
            var result = new MaintainabilityAnalysisResult
            {
                Success = true,
                TargetPath = projectPath,
                MaintainabilityIndex = 75.0, // Placeholder
                Grade = "B", // Placeholder
                Metrics = new MaintainabilityMetrics
                {
                    LinesOfCode = 1000, // Placeholder
                    CyclomaticComplexity = 50, // Placeholder
                    Coupling = 5, // Placeholder
                    DepthOfInheritance = 1.5 // Placeholder
                },
                Recommendations = new List<Recommendation>(),
                ExecutionTime = stopwatch.Elapsed
            };

            _logger.LogInformation("✅ Maintainability analysis completed for {ProjectPath}", projectPath);
            return Task.FromResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Maintainability analysis failed for {ProjectPath}", projectPath);
            return Task.FromResult(new MaintainabilityAnalysisResult
            {
                Success = false,
                TargetPath = projectPath,
                ExecutionTime = stopwatch.Elapsed
            });
        }
    }

    public Task<HotspotAnalysisResult> IdentifyHotspotsAsync(string path, HotspotOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("🔥 Starting hotspot analysis for {Path}", path);

        try
        {
            var result = new HotspotAnalysisResult
            {
                Success = true,
                TargetPath = path,
                Hotspots = new List<ComplexityHotspot>(),
                Summary = new HotspotSummary()
            };

            // For now, return empty results. This would analyze multiple files
            result.Summary = new HotspotSummary
            {
                TotalFiles = 0,
                ProblematicFiles = 0,
                CriticalIssues = 0,
                ActionableItems = 0
            };

            result.ExecutionTime = stopwatch.Elapsed;
            _logger.LogInformation("✅ Hotspot analysis completed for {Path}", path);

            return Task.FromResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Hotspot analysis failed for {Path}", path);
            return Task.FromResult(new HotspotAnalysisResult
            {
                Success = false,
                TargetPath = path,
                ExecutionTime = stopwatch.Elapsed
            });
        }
    }

    private MethodComplexity AnalyzeMethodComplexity(MethodDeclarationSyntax method, ComplexityOptions options)
    {
        var complexity = new MethodComplexity
        {
            MethodName = method.Identifier.Text,
            LineNumber = method.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
            CyclomaticComplexity = CalculateCyclomaticComplexity(method),
            CognitiveComplexity = options.IncludeCognitive ? CalculateCognitiveComplexity(method) : 0
        };

        complexity.Severity = DetermineSeverity(complexity, options.Threshold);
        complexity.Explanation = GenerateExplanation(complexity);

        return complexity;
    }

    private int CalculateCyclomaticComplexity(MethodDeclarationSyntax method)
    {
        // Basic implementation - count control flow statements
        int complexity = 1; // Base complexity

        // Count if, while, for, foreach, switch, etc.
        var controlFlowNodes = method.DescendantNodes()
            .OfType<StatementSyntax>()
            .Where(s => s is IfStatementSyntax || s is WhileStatementSyntax ||
                       s is ForStatementSyntax || s is ForEachStatementSyntax ||
                       s is SwitchStatementSyntax);

        complexity += controlFlowNodes.Count();

        // Count && and || operators
        var binaryExpressions = method.DescendantNodes()
            .OfType<BinaryExpressionSyntax>()
            .Where(b => b.OperatorToken.Text == "&&" || b.OperatorToken.Text == "||");

        complexity += binaryExpressions.Count();

        return complexity;
    }

    private int CalculateCognitiveComplexity(MethodDeclarationSyntax method)
    {
        // Simplified cognitive complexity calculation
        int complexity = 0;

        // Each nesting level adds complexity
        var nestingLevel = 0;
        foreach (var node in method.DescendantNodesAndSelf())
        {
            if (node is BlockSyntax)
            {
                nestingLevel++;
                if (nestingLevel > 1)
                {
                    complexity += nestingLevel - 1;
                }
            }
        }

        // Add complexity for control structures
        var controlStructures = method.DescendantNodes()
            .OfType<StatementSyntax>()
            .Count(s => s is IfStatementSyntax || s is WhileStatementSyntax ||
                       s is ForStatementSyntax || s is ForEachStatementSyntax ||
                       s is SwitchStatementSyntax);

        complexity += controlStructures;

        return complexity;
    }

    private ComplexitySeverity DetermineSeverity(MethodComplexity complexity, int threshold)
    {
        var maxComplexity = Math.Max(complexity.CyclomaticComplexity, complexity.CognitiveComplexity);

        if (maxComplexity >= threshold * 2) return ComplexitySeverity.Critical;
        if (maxComplexity >= threshold * 1.5) return ComplexitySeverity.High;
        if (maxComplexity >= threshold) return ComplexitySeverity.Medium;
        return ComplexitySeverity.Low;
    }

    private string GenerateExplanation(MethodComplexity complexity)
    {
        var explanations = new List<string>();

        if (complexity.CyclomaticComplexity > 10)
            explanations.Add($"high cyclomatic complexity ({complexity.CyclomaticComplexity})");

        if (complexity.CognitiveComplexity > 15)
            explanations.Add($"high cognitive complexity ({complexity.CognitiveComplexity})");

        return explanations.Any() ? string.Join(", ", explanations) : "within acceptable limits";
    }

    private ComplexitySummary CalculateSummary(List<MethodComplexity> methods, int threshold)
    {
        var summary = new ComplexitySummary
        {
            TotalMethods = methods.Count,
            ComplexMethods = methods.Count(m => Math.Max(m.CyclomaticComplexity, m.CognitiveComplexity) >= threshold),
            AverageComplexity = methods.Any() ? methods.Average(m => Math.Max(m.CyclomaticComplexity, m.CognitiveComplexity)) : 0,
            SeverityDistribution = new Dictionary<string, int>()
        };

        foreach (var severity in Enum.GetValues<ComplexitySeverity>())
        {
            summary.SeverityDistribution[severity.ToString().ToLower()] =
                methods.Count(m => m.Severity == severity);
        }

        return summary;
    }

    private List<Recommendation> GenerateRecommendations(List<MethodComplexity> methods, ComplexitySummary summary)
    {
        var recommendations = new List<Recommendation>();

        if (summary.ComplexMethods > summary.TotalMethods * 0.2)
        {
            recommendations.Add(new Recommendation
            {
                Priority = "high",
                Action = "Refactor complex methods into smaller, focused functions",
                ExpectedBenefit = $"Reduce complexity by {summary.AverageComplexity * 0.3:F1} points on average",
                Effort = "high"
            });
        }

        if (summary.SeverityDistribution["critical"] > 0)
        {
            recommendations.Add(new Recommendation
            {
                Priority = "critical",
                Action = "Immediately refactor critical complexity methods",
                ExpectedBenefit = "Prevent maintenance issues and bugs",
                Effort = "medium"
            });
        }

        return recommendations;
    }
}