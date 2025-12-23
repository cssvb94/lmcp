using Microsoft.Extensions.Logging;
using LMCP.Core.Models.Roslynator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.RegularExpressions;

namespace LMCP.Server.Services;

/// <summary>
/// Service for analyzing architecture compliance and detecting violations
/// </summary>
public class ArchitectureComplianceService : IArchitectureComplianceService
{
    private readonly ILogger<ArchitectureComplianceService> _logger;

    public ArchitectureComplianceService(ILogger<ArchitectureComplianceService> logger)
    {
        _logger = logger;
    }

    public async Task<ArchitectureComplianceResult> CheckComplianceAsync(ArchitectureComplianceOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("🔍 Starting architecture compliance check for {Patterns}", string.Join(", ", options.IncludePatterns));

        try
        {
            var result = new ArchitectureComplianceResult
            {
                Success = true,
                TargetPath = string.Join(", ", options.IncludePatterns),
                Violations = new List<ArchitectureViolation>(),
                Summary = new ArchitectureSummary(),
                Recommendations = new List<ComplianceRecommendation>()
            };

            // Get files to analyze
            var filesToAnalyze = GetFilesToAnalyze(options);
            result.Summary.TotalFilesAnalyzed = filesToAnalyze.Count;

            foreach (var file in filesToAnalyze)
            {
                var violations = await AnalyzeFileComplianceAsync(file, options);
                result.Violations.AddRange(violations);
            }

            // Update summary
            UpdateSummary(result.Summary, result.Violations);

            // Generate recommendations
            result.Recommendations = GenerateRecommendations(result.Violations);

            result.ExecutionTime = stopwatch.Elapsed;
            _logger.LogInformation("✅ Architecture compliance check completed: {ViolationCount} violations found in {FileCount} files",
                result.Violations.Count, result.Summary.FilesWithViolations);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error during architecture compliance check");
            return new ArchitectureComplianceResult
            {
                Success = false,
                TargetPath = string.Join(", ", options.IncludePatterns),
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<ArchitectureAnalysisResult> AnalyzeArchitectureAsync(ArchitectureAnalysisOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("🔍 Starting architecture analysis");

        try
        {
            var result = new ArchitectureAnalysisResult
            {
                Success = true,
                TargetPath = options.TargetPath,
                Violations = new List<ArchitectureViolation>(),
                Metrics = new AnalysisMetrics(),
                ExecutionTime = TimeSpan.Zero
            };

            // Perform compliance check first
            var complianceOptions = new ArchitectureComplianceOptions
            {
                IncludePatterns = new List<string> { "*.cs" },
                ExcludePatterns = new List<string> { "*/bin/*", "*/obj/*", "*/Test*" },
                EnabledRules = options.FocusRules.Any() ? options.FocusRules : Enum.GetValues<ArchitectureRule>().ToList(),
                IncludeDependencyAnalysis = true,
                MaxViolationsPerFile = 50
            };

            var complianceResult = await CheckComplianceAsync(complianceOptions);
            result.Violations = complianceResult.Violations;

            // Calculate metrics
            result.Metrics.TotalTypes = complianceResult.Summary.TotalFilesAnalyzed;
            result.Metrics.LayerViolations = result.Violations.Count(v => v.Rule == ArchitectureRule.LayerViolation);
            result.Metrics.AverageDependenciesPerType = 2.5; // Placeholder

            if (options.GenerateDependencyGraph)
            {
                result.DependencyGraph = GenerateDependencyGraph(options.TargetPath);
            }

            result.ExecutionTime = stopwatch.Elapsed;
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error during architecture analysis");
            return new ArchitectureAnalysisResult
            {
                Success = false,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<ArchitectureReportResult> GenerateArchitectureReportAsync(ArchitectureReportOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("📋 Generating architecture report in {Format} format", options.Format);

        try
        {
            // Perform compliance check
            var complianceOptions = new ArchitectureComplianceOptions
            {
                IncludePatterns = new List<string> { "*.cs" },
                ExcludePatterns = new List<string> { "*/bin/*", "*/obj/*", "*/Test*" },
                EnabledRules = Enum.GetValues<ArchitectureRule>().ToList(),
                IncludeDependencyAnalysis = true,
                MaxViolationsPerFile = 50
            };

            var complianceResult = await CheckComplianceAsync(complianceOptions);

            string reportContent;
            switch (options.Format.ToLower())
            {
                case "json":
                    reportContent = System.Text.Json.JsonSerializer.Serialize(complianceResult, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                    break;
                case "sarif":
                    reportContent = GenerateSarifReport(complianceResult);
                    break;
                default:
                    reportContent = GenerateTextReport(complianceResult);
                    break;
            }

            var result = new ArchitectureReportResult
            {
                Success = complianceResult.Success,
                Format = options.Format,
                ReportContent = reportContent,
                ComplianceData = complianceResult,
                ExecutionTime = stopwatch.Elapsed
            };

            _logger.LogInformation("✅ Architecture report generation completed: {Format} format, {Size} chars", options.Format, reportContent.Length);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error generating architecture report");
            return new ArchitectureReportResult
            {
                Success = false,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    private List<string> GetFilesToAnalyze(ArchitectureComplianceOptions options)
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

    private async Task<List<ArchitectureViolation>> AnalyzeFileComplianceAsync(string filePath, ArchitectureComplianceOptions options)
    {
        var violations = new List<ArchitectureViolation>();

        try
        {
            var content = await File.ReadAllTextAsync(filePath);
            var tree = CSharpSyntaxTree.ParseText(content);
            var root = tree.GetRoot();

            // Analyze different rules
            if (options.EnabledRules.Contains(ArchitectureRule.IncorrectNamingConvention))
                violations.AddRange(AnalyzeNamingConventions(root, filePath));

            if (options.EnabledRules.Contains(ArchitectureRule.LargeClass))
                violations.AddRange(AnalyzeLargeClasses(root, filePath));

            if (options.EnabledRules.Contains(ArchitectureRule.MissingDocumentation))
                violations.AddRange(AnalyzeMissingDocumentation(root, filePath));

            if (options.EnabledRules.Contains(ArchitectureRule.TightCoupling))
                violations.AddRange(AnalyzeTightCoupling(root, filePath));

            if (options.EnabledRules.Contains(ArchitectureRule.ViolatesSOLID))
                violations.AddRange(AnalyzeSOLIDViolations(root, filePath));

            // Limit violations per file
            return violations.Take(options.MaxViolationsPerFile).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error analyzing file {FilePath}", filePath);
            return violations;
        }
    }

    private List<ArchitectureViolation> AnalyzeNamingConventions(SyntaxNode root, string filePath)
    {
        var violations = new List<ArchitectureViolation>();

        var classes = root.DescendantNodes().OfType<ClassDeclarationSyntax>();
        var interfaces = root.DescendantNodes().OfType<InterfaceDeclarationSyntax>();
        var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>();

        foreach (var classDecl in classes)
        {
            var className = classDecl.Identifier.Text;
            if (!char.IsUpper(className[0]) || className.Contains('_'))
            {
                var lineNumber = classDecl.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                violations.Add(new ArchitectureViolation
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    Rule = ArchitectureRule.IncorrectNamingConvention,
                    Severity = ArchitectureSeverity.Low,
                    Title = "Class naming convention violation",
                    Description = $"Class '{className}' does not follow PascalCase convention or contains underscores.",
                    ViolatingCode = classDecl.Identifier.Text,
                    ExpectedPattern = "PascalCase",
                    ActualPattern = className,
                    RiskScore = 1.0
                });
            }
        }

        foreach (var interfaceDecl in interfaces)
        {
            var interfaceName = interfaceDecl.Identifier.Text;
            if (!interfaceName.StartsWith('I') || !char.IsUpper(interfaceName[1]))
            {
                var lineNumber = interfaceDecl.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                violations.Add(new ArchitectureViolation
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    Rule = ArchitectureRule.IncorrectNamingConvention,
                    Severity = ArchitectureSeverity.Low,
                    Title = "Interface naming convention violation",
                    Description = $"Interface '{interfaceName}' should start with 'I' and follow PascalCase.",
                    ViolatingCode = interfaceDecl.Identifier.Text,
                    ExpectedPattern = "IPascalCase",
                    ActualPattern = interfaceName,
                    RiskScore = 1.0
                });
            }
        }

        return violations;
    }

    private List<ArchitectureViolation> AnalyzeLargeClasses(SyntaxNode root, string filePath)
    {
        var violations = new List<ArchitectureViolation>();

        var classes = root.DescendantNodes().OfType<ClassDeclarationSyntax>();

        foreach (var classDecl in classes)
        {
            var methods = classDecl.DescendantNodes().OfType<MethodDeclarationSyntax>().Count();
            var properties = classDecl.DescendantNodes().OfType<PropertyDeclarationSyntax>().Count();
            var fields = classDecl.DescendantNodes().OfType<FieldDeclarationSyntax>().Count();

            var totalMembers = methods + properties + fields;

            if (totalMembers > 20) // Threshold for large class
            {
                var lineNumber = classDecl.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                violations.Add(new ArchitectureViolation
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    Rule = ArchitectureRule.LargeClass,
                    Severity = ArchitectureSeverity.Medium,
                    Title = "Large class detected",
                    Description = $"Class '{classDecl.Identifier.Text}' has {totalMembers} members, which may indicate it has too many responsibilities.",
                    ViolatingCode = classDecl.Identifier.Text,
                    ExpectedPattern = "< 20 members",
                    ActualPattern = $"{totalMembers} members",
                    RiskScore = 3.0
                });
            }
        }

        return violations;
    }

    private List<ArchitectureViolation> AnalyzeMissingDocumentation(SyntaxNode root, string filePath)
    {
        var violations = new List<ArchitectureViolation>();

        var publicMethods = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(m => m.Modifiers.Any(mod => mod.Text == "public"));

        foreach (var method in publicMethods)
        {
            var hasDocumentation = method.GetLeadingTrivia()
                .Any(t => t.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.SingleLineDocumentationCommentTrivia) ||
                         t.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.MultiLineDocumentationCommentTrivia));

            if (!hasDocumentation)
            {
                var lineNumber = method.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                violations.Add(new ArchitectureViolation
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    Rule = ArchitectureRule.MissingDocumentation,
                    Severity = ArchitectureSeverity.Low,
                    Title = "Missing XML documentation",
                    Description = $"Public method '{method.Identifier.Text}' lacks XML documentation comments.",
                    ViolatingCode = method.Identifier.Text,
                    ExpectedPattern = "/// <summary> documentation",
                    ActualPattern = "No documentation",
                    RiskScore = 1.5
                });
            }
        }

        return violations;
    }

    private List<ArchitectureViolation> AnalyzeTightCoupling(SyntaxNode root, string filePath)
    {
        var violations = new List<ArchitectureViolation>();

        var classes = root.DescendantNodes().OfType<ClassDeclarationSyntax>();

        foreach (var classDecl in classes)
        {
            var constructorParameters = classDecl.DescendantNodes()
                .OfType<ConstructorDeclarationSyntax>()
                .SelectMany(c => c.ParameterList.Parameters)
                .Count();

            if (constructorParameters > 5) // Many dependencies indicate tight coupling
            {
                var lineNumber = classDecl.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                violations.Add(new ArchitectureViolation
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    Rule = ArchitectureRule.TightCoupling,
                    Severity = ArchitectureSeverity.Medium,
                    Title = "Tight coupling detected",
                    Description = $"Class '{classDecl.Identifier.Text}' has {constructorParameters} constructor parameters, indicating potential tight coupling.",
                    ViolatingCode = classDecl.Identifier.Text,
                    ExpectedPattern = "< 5 dependencies",
                    ActualPattern = $"{constructorParameters} dependencies",
                    RiskScore = 2.5
                });
            }
        }

        return violations;
    }

    private List<ArchitectureViolation> AnalyzeSOLIDViolations(SyntaxNode root, string filePath)
    {
        var violations = new List<ArchitectureViolation>();

        var classes = root.DescendantNodes().OfType<ClassDeclarationSyntax>();

        foreach (var classDecl in classes)
        {
            var methods = classDecl.DescendantNodes().OfType<MethodDeclarationSyntax>();
            var interfaces = classDecl.BaseList?.Types
                .Where(t => t.Type is IdentifierNameSyntax ins && ins.Identifier.Text.StartsWith('I'))
                .Count() ?? 0;

            // Check Single Responsibility Principle - too many methods
            if (methods.Count() > 15)
            {
                var lineNumber = classDecl.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                violations.Add(new ArchitectureViolation
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    Rule = ArchitectureRule.ViolatesSOLID,
                    Severity = ArchitectureSeverity.Medium,
                    Title = "Potential SOLID violation",
                    Description = $"Class '{classDecl.Identifier.Text}' has {methods.Count()} methods, which may violate Single Responsibility Principle.",
                    ViolatingCode = classDecl.Identifier.Text,
                    ExpectedPattern = "< 15 methods per class",
                    ActualPattern = $"{methods.Count()} methods",
                    RiskScore = 3.0
                });
            }

            // Check Interface Segregation - too many interfaces
            if (interfaces > 3)
            {
                violations.Add(new ArchitectureViolation
                {
                    FilePath = filePath,
                    LineNumber = classDecl.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                    Rule = ArchitectureRule.ViolatesSOLID,
                    Severity = ArchitectureSeverity.Low,
                    Title = "Potential Interface Segregation violation",
                    Description = $"Class '{classDecl.Identifier.Text}' implements {interfaces} interfaces, which may violate Interface Segregation Principle.",
                    ViolatingCode = classDecl.Identifier.Text,
                    ExpectedPattern = "< 3 interfaces per class",
                    ActualPattern = $"{interfaces} interfaces",
                    RiskScore = 1.5
                });
            }
        }

        return violations;
    }

    private void UpdateSummary(ArchitectureSummary summary, List<ArchitectureViolation> violations)
    {
        summary.TotalViolations = violations.Count;
        summary.FilesWithViolations = violations.Select(v => v.FilePath).Distinct().Count();
        summary.CriticalViolations = violations.Count(v => v.Severity == ArchitectureSeverity.Critical);
        summary.ComplianceScore = CalculateComplianceScore(violations);
        summary.ComplianceLevel = GetComplianceLevel(summary.ComplianceScore);

        foreach (var violation in violations)
        {
            if (!summary.ViolationsByRule.ContainsKey(violation.Rule))
                summary.ViolationsByRule[violation.Rule] = 0;
            summary.ViolationsByRule[violation.Rule]++;

            if (!summary.ViolationsBySeverity.ContainsKey(violation.Severity))
                summary.ViolationsBySeverity[violation.Severity] = 0;
            summary.ViolationsBySeverity[violation.Severity]++;

            var category = GetCategoryForRule(violation.Rule);
            if (!summary.ViolationsByCategory.ContainsKey(category))
                summary.ViolationsByCategory[category] = 0;
            summary.ViolationsByCategory[category]++;
        }
    }

    private double CalculateComplianceScore(List<ArchitectureViolation> violations)
    {
        if (violations.Count == 0) return 100.0;

        var totalRisk = violations.Sum(v => v.RiskScore);
        var maxPossibleRisk = violations.Count * 5.0; // Max risk per violation
        return Math.Max(0, 100 - (totalRisk / maxPossibleRisk * 100));
    }

    private string GetComplianceLevel(double score)
    {
        if (score >= 90) return "Excellent";
        if (score >= 75) return "Good";
        if (score >= 60) return "Fair";
        return "Poor";
    }

    private string GetCategoryForRule(ArchitectureRule rule)
    {
        return rule switch
        {
            ArchitectureRule.LayerViolation or ArchitectureRule.CircularDependency or ArchitectureRule.ForbiddenDependency => "Dependencies",
            ArchitectureRule.IncorrectNamingConvention => "Naming",
            ArchitectureRule.MissingDocumentation => "Documentation",
            ArchitectureRule.LargeClass or ArchitectureRule.GodObject => "Size",
            ArchitectureRule.TightCoupling => "Coupling",
            ArchitectureRule.ViolatesSOLID => "Design Principles",
            _ => "Other"
        };
    }

    private List<ComplianceRecommendation> GenerateRecommendations(List<ArchitectureViolation> violations)
    {
        var recommendations = new List<ComplianceRecommendation>();

        if (violations.Any(v => v.Rule == ArchitectureRule.LargeClass))
        {
            recommendations.Add(new ComplianceRecommendation
            {
                Priority = "high",
                Action = "Refactor large classes by extracting smaller, focused classes",
                ExpectedBenefit = "Improved maintainability and testability",
                Effort = "high",
                AffectedFiles = violations.Where(v => v.Rule == ArchitectureRule.LargeClass).Select(v => v.FilePath).Distinct().ToList()
            });
        }

        if (violations.Any(v => v.Rule == ArchitectureRule.ViolatesSOLID))
        {
            recommendations.Add(new ComplianceRecommendation
            {
                Priority = "high",
                Action = "Apply SOLID principles - separate concerns into different classes",
                ExpectedBenefit = "Better code organization and extensibility",
                Effort = "high",
                AffectedFiles = violations.Where(v => v.Rule == ArchitectureRule.ViolatesSOLID).Select(v => v.FilePath).Distinct().ToList()
            });
        }

        if (violations.Any(v => v.Rule == ArchitectureRule.MissingDocumentation))
        {
            recommendations.Add(new ComplianceRecommendation
            {
                Priority = "medium",
                Action = "Add XML documentation comments to all public members",
                ExpectedBenefit = "Improved API usability and maintainability",
                Effort = "medium",
                AffectedFiles = violations.Where(v => v.Rule == ArchitectureRule.MissingDocumentation).Select(v => v.FilePath).Distinct().ToList()
            });
        }

        if (violations.Count(v => v.Severity == ArchitectureSeverity.Critical) > 10)
        {
            recommendations.Add(new ComplianceRecommendation
            {
                Priority = "critical",
                Action = "Implement comprehensive architecture review and refactoring plan",
                ExpectedBenefit = "Significant improvement in code quality and maintainability",
                Effort = "high",
                AffectedFiles = violations.Where(v => v.Severity == ArchitectureSeverity.Critical).Select(v => v.FilePath).Distinct().ToList()
            });
        }

        return recommendations;
    }

    private DependencyGraph GenerateDependencyGraph(string targetPath)
    {
        // Placeholder implementation
        return new DependencyGraph
        {
            Dependencies = new Dictionary<string, List<string>>(),
            LayerMappings = new Dictionary<string, string>(),
            CircularDependencies = new List<CircularDependency>()
        };
    }

    private string GenerateSarifReport(ArchitectureComplianceResult result)
    {
        var sarif = new
        {
            version = "2.1.0",
            runs = new[]
            {
                new
                {
                    tool = new
                    {
                        driver = new
                        {
                            name = "LMCP Architecture Compliance",
                            version = "1.0.0"
                        }
                    },
                    results = result.Violations.Select(v => new
                    {
                        ruleId = v.Rule.ToString(),
                        level = v.Severity.ToString().ToLower(),
                        message = new { text = v.Description },
                        locations = new[]
                        {
                            new
                            {
                                physicalLocation = new
                                {
                                    artifactLocation = new { uri = v.FilePath },
                                    region = new { startLine = v.LineNumber }
                                }
                            }
                        }
                    }).ToArray()
                }
            }
        };

        return System.Text.Json.JsonSerializer.Serialize(sarif, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    }

    private string GenerateTextReport(ArchitectureComplianceResult result)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Architecture Compliance Report");
        sb.AppendLine("==============================");
        sb.AppendLine();
        sb.AppendLine($"Compliance Score: {result.Summary.ComplianceScore:F1}% ({result.Summary.ComplianceLevel})");
        sb.AppendLine();
        sb.AppendLine("Summary:");
        sb.AppendLine($"- Total files analyzed: {result.Summary.TotalFilesAnalyzed}");
        sb.AppendLine($"- Total violations: {result.Summary.TotalViolations}");
        sb.AppendLine($"- Critical violations: {result.Summary.CriticalViolations}");
        sb.AppendLine($"- Files with violations: {result.Summary.FilesWithViolations}");
        sb.AppendLine();
        sb.AppendLine("Violations by rule:");
        foreach (var rule in result.Summary.ViolationsByRule)
        {
            sb.AppendLine($"- {rule.Key}: {rule.Value}");
        }
        sb.AppendLine();
        sb.AppendLine("Top Violations:");
        foreach (var violation in result.Violations.OrderByDescending(v => (int)v.Severity).Take(10))
        {
            sb.AppendLine($"- {violation.FilePath}:{violation.LineNumber} [{violation.Severity}] {violation.Title}");
            sb.AppendLine($"  {violation.Description}");
            sb.AppendLine();
        }

        if (result.Recommendations.Any())
        {
            sb.AppendLine("Recommendations:");
            foreach (var rec in result.Recommendations)
            {
                sb.AppendLine($"- [{rec.Priority.ToUpper()}] {rec.Action}");
                sb.AppendLine($"  Expected benefit: {rec.ExpectedBenefit}");
                sb.AppendLine($"  Effort: {rec.Effort}");
                sb.AppendLine();
            }
        }

        return sb.ToString();
    }
}