using Microsoft.Extensions.Logging;
using LMCP.Core.Models.Roslynator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.RegularExpressions;

namespace LMCP.Server.Services;

/// <summary>
/// Service for analyzing OWASP security vulnerabilities in code
/// </summary>
public class OwaspSecurityService : IOwaspSecurityService
{
    private readonly ILogger<OwaspSecurityService> _logger;

    public OwaspSecurityService(ILogger<OwaspSecurityService> logger)
    {
        _logger = logger;
    }

    public async Task<OwaspSecurityResult> AnalyzeSecurityAsync(OwaspSecurityOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("🔒 Starting OWASP security analysis for {Patterns}", string.Join(", ", options.IncludePatterns));

        try
        {
            var result = new OwaspSecurityResult
            {
                Success = true,
                TargetPath = string.Join(", ", options.IncludePatterns),
                Vulnerabilities = new List<SecurityVulnerability>(),
                Summary = new OwaspSummary(),
                Recommendations = new List<SecurityRecommendation>(),
                Metadata = new Dictionary<string, object>
                {
                    ["AnalysisType"] = "OWASP Security Scan",
                    ["RulesEnabled"] = options.EnabledVulnerabilities.Count
                }
            };

            // Get files to analyze
            var filesToAnalyze = GetFilesToAnalyze(options);
            result.Summary.TotalFilesAnalyzed = filesToAnalyze.Count;

            foreach (var file in filesToAnalyze)
            {
                var vulnerabilities = await AnalyzeFileSecurityAsync(file, options);
                result.Vulnerabilities.AddRange(vulnerabilities);
            }

            // Update summary
            UpdateSummary(result.Summary, result.Vulnerabilities);

            // Generate recommendations
            result.Recommendations = GenerateRecommendations(result.Vulnerabilities);

            result.ExecutionTime = stopwatch.Elapsed;
            _logger.LogInformation("✅ OWASP security analysis completed: {VulnerabilityCount} vulnerabilities found in {FileCount} files",
                result.Vulnerabilities.Count, result.Summary.FilesWithVulnerabilities);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error during OWASP security analysis");
            return new OwaspSecurityResult
            {
                Success = false,
                TargetPath = string.Join(", ", options.IncludePatterns),
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<OwaspAnalysisResult> PerformDeepAnalysisAsync(OwaspAnalysisOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("🔬 Starting deep OWASP analysis");

        try
        {
            var result = new OwaspAnalysisResult
            {
                Success = true,
                TargetPath = options.TargetPath,
                Vulnerabilities = new List<SecurityVulnerability>(),
                Metrics = new OwaspAnalysisMetrics(),
                ExecutionTime = TimeSpan.Zero
            };

            // Perform security analysis first
            var securityOptions = new OwaspSecurityOptions
            {
                IncludePatterns = new List<string> { "*.cs" },
                ExcludePatterns = new List<string> { "*/bin/*", "*/obj/*", "*/Test*" },
                EnabledVulnerabilities = options.FocusVulnerabilities.Any() ? options.FocusVulnerabilities : Enum.GetValues<OwaspVulnerability>().ToList(),
                IncludeDataFlowAnalysis = true,
                IncludeTaintAnalysis = true,
                MaxVulnerabilitiesPerFile = 50
            };

            var securityResult = await AnalyzeSecurityAsync(securityOptions);
            result.Vulnerabilities = securityResult.Vulnerabilities;

            // Calculate metrics
            result.Metrics.TotalMethods = 0; // Would need to count from analysis
            result.Metrics.TotalClasses = 0;
            result.Metrics.EntryPoints = options.EntryPoints.Count;
            result.Metrics.AnalysisCoverage = 85.0; // Placeholder

            if (options.EnableDeepAnalysis)
            {
                result.TaintAnalysis = PerformTaintAnalysis(options);
                result.DataFlowGraph = BuildDataFlowGraph(options);
            }

            result.ExecutionTime = stopwatch.Elapsed;
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error during deep OWASP analysis");
            return new OwaspAnalysisResult
            {
                Success = false,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<OwaspReportResult> GenerateSecurityReportAsync(OwaspReportOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("📋 Generating OWASP security report in {Format} format", options.Format);

        try
        {
            // Perform security analysis
            var securityOptions = new OwaspSecurityOptions
            {
                IncludePatterns = new List<string> { "*.cs" },
                ExcludePatterns = new List<string> { "*/bin/*", "*/obj/*", "*/Test*" },
                EnabledVulnerabilities = Enum.GetValues<OwaspVulnerability>().ToList(),
                IncludeDataFlowAnalysis = true,
                IncludeTaintAnalysis = true,
                MaxVulnerabilitiesPerFile = 50
            };

            var securityResult = await AnalyzeSecurityAsync(securityOptions);

            string reportContent;
            switch (options.Format.ToLower())
            {
                case "json":
                    reportContent = System.Text.Json.JsonSerializer.Serialize(securityResult, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                    break;
                case "sarif":
                    reportContent = GenerateSarifReport(securityResult);
                    break;
                case "owasp":
                    reportContent = GenerateOwaspReport(securityResult);
                    break;
                default:
                    reportContent = GenerateTextReport(securityResult);
                    break;
            }

            var result = new OwaspReportResult
            {
                Success = securityResult.Success,
                Format = options.Format,
                ReportContent = reportContent,
                SecurityData = securityResult,
                ExecutionTime = stopwatch.Elapsed
            };

            _logger.LogInformation("✅ OWASP security report generation completed: {Format} format, {Size} chars", options.Format, reportContent.Length);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error generating OWASP security report");
            return new OwaspReportResult
            {
                Success = false,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    private List<string> GetFilesToAnalyze(OwaspSecurityOptions options)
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

    private async Task<List<SecurityVulnerability>> AnalyzeFileSecurityAsync(string filePath, OwaspSecurityOptions options)
    {
        var vulnerabilities = new List<SecurityVulnerability>();

        try
        {
            var content = await File.ReadAllTextAsync(filePath);
            var tree = CSharpSyntaxTree.ParseText(content);
            var root = tree.GetRoot();

            // Analyze different vulnerability types
            if (options.EnabledVulnerabilities.Contains(OwaspVulnerability.SqlInjection))
                vulnerabilities.AddRange(AnalyzeSqlInjection(root, filePath));

            if (options.EnabledVulnerabilities.Contains(OwaspVulnerability.CommandInjection))
                vulnerabilities.AddRange(AnalyzeCommandInjection(root, filePath));

            if (options.EnabledVulnerabilities.Contains(OwaspVulnerability.Xss))
                vulnerabilities.AddRange(AnalyzeXss(root, filePath));

            if (options.EnabledVulnerabilities.Contains(OwaspVulnerability.PathTraversal))
                vulnerabilities.AddRange(AnalyzePathTraversal(root, filePath));

            if (options.EnabledVulnerabilities.Contains(OwaspVulnerability.InsecureDeserialization))
                vulnerabilities.AddRange(AnalyzeInsecureDeserialization(root, filePath));

            if (options.EnabledVulnerabilities.Contains(OwaspVulnerability.BrokenAuthentication))
                vulnerabilities.AddRange(AnalyzeBrokenAuthentication(root, filePath));

            if (options.EnabledVulnerabilities.Contains(OwaspVulnerability.InsecureCryptography))
                vulnerabilities.AddRange(AnalyzeInsecureCryptography(root, filePath));

            if (options.EnabledVulnerabilities.Contains(OwaspVulnerability.SensitiveDataExposure))
                vulnerabilities.AddRange(AnalyzeSensitiveDataExposure(root, filePath));

            // Limit vulnerabilities per file
            return vulnerabilities.Take(options.MaxVulnerabilitiesPerFile).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error analyzing file {FilePath}", filePath);
            return vulnerabilities;
        }
    }

    private List<SecurityVulnerability> AnalyzeSqlInjection(SyntaxNode root, string filePath)
    {
        var vulnerabilities = new List<SecurityVulnerability>();

        var stringInterpolations = root.DescendantNodes().OfType<InterpolatedStringExpressionSyntax>();
        var stringConcats = root.DescendantNodes().OfType<BinaryExpressionSyntax>()
            .Where(b => b.OperatorToken.Text == "+" &&
                       (b.Left.ToString().Contains("\"") || b.Right.ToString().Contains("\"")));

        var sqlKeywords = new[] { "SELECT", "INSERT", "UPDATE", "DELETE", "EXEC", "EXECUTE" };

        foreach (var interp in stringInterpolations)
        {
            var sqlMatch = sqlKeywords.Any(kw => interp.ToString().ToUpper().Contains(kw));
            if (sqlMatch && interp.Contents.Any(c => c is InterpolationSyntax))
            {
                var lineNumber = interp.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                vulnerabilities.Add(new SecurityVulnerability
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    StartColumn = interp.Span.Start,
                    EndColumn = interp.Span.End,
                    VulnerabilityType = OwaspVulnerability.SqlInjection,
                    Severity = OwaspSeverity.High,
                    Title = "Potential SQL Injection",
                    Description = "String interpolation with user input detected in SQL-like query. This could lead to SQL injection attacks.",
                    CodeSnippet = interp.ToString(),
                    CweId = "CWE-89",
                    OwaspReference = "A01:2021-Injection",
                    CvssScore = 8.5,
                    RiskLevel = RiskLevel.High,
                    MitigationSteps = new List<string>
                    {
                        "Use parameterized queries or prepared statements",
                        "Validate and sanitize all user inputs",
                        "Use ORM with proper parameterization"
                    },
                    Evidence = new Dictionary<string, object>
                    {
                        ["HasUserInput"] = true,
                        ["SqlKeywords"] = sqlKeywords.Where(kw => interp.ToString().ToUpper().Contains(kw)).ToList()
                    }
                });
            }
        }

        return vulnerabilities;
    }

    private List<SecurityVulnerability> AnalyzeCommandInjection(SyntaxNode root, string filePath)
    {
        var vulnerabilities = new List<SecurityVulnerability>();

        var invocations = root.DescendantNodes().OfType<InvocationExpressionSyntax>();

        foreach (var invocation in invocations)
        {
            var methodName = invocation.Expression.ToString();
            if (methodName.Contains("Process.Start") || methodName.Contains("cmd") || methodName.Contains("bash"))
            {
                var args = invocation.ArgumentList.Arguments;
                foreach (var arg in args)
                {
                    if (arg.Expression is IdentifierNameSyntax || arg.Expression is MemberAccessExpressionSyntax)
                    {
                        var lineNumber = invocation.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                        vulnerabilities.Add(new SecurityVulnerability
                        {
                            FilePath = filePath,
                            LineNumber = lineNumber,
                            StartColumn = invocation.Span.Start,
                            EndColumn = invocation.Span.End,
                            VulnerabilityType = OwaspVulnerability.CommandInjection,
                            Severity = OwaspSeverity.Critical,
                            Title = "Potential Command Injection",
                            Description = "Process execution with variable input detected. This could allow command injection attacks.",
                            CodeSnippet = invocation.ToString(),
                            CweId = "CWE-78",
                            OwaspReference = "A03:2021-Injection",
                            CvssScore = 9.3,
                            RiskLevel = RiskLevel.Critical,
                            MitigationSteps = new List<string>
                            {
                                "Validate and whitelist allowed commands",
                                "Use ProcessStartInfo with explicit argument arrays",
                                "Avoid shell execution when possible"
                            },
                            Evidence = new Dictionary<string, object>
                            {
                                ["Method"] = methodName,
                                ["HasVariableInput"] = true
                            }
                        });
                    }
                }
            }
        }

        return vulnerabilities;
    }

    private List<SecurityVulnerability> AnalyzeXss(SyntaxNode root, string filePath)
    {
        var vulnerabilities = new List<SecurityVulnerability>();

        var assignments = root.DescendantNodes().OfType<AssignmentExpressionSyntax>();
        var returns = root.DescendantNodes().OfType<ReturnStatementSyntax>();

        foreach (var assignment in assignments)
        {
            if (assignment.Left.ToString().ToLower().Contains("html") ||
                assignment.Left.ToString().ToLower().Contains("innerhtml"))
            {
                var lineNumber = assignment.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                vulnerabilities.Add(new SecurityVulnerability
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    StartColumn = assignment.Span.Start,
                    EndColumn = assignment.Span.End,
                    VulnerabilityType = OwaspVulnerability.Xss,
                    Severity = OwaspSeverity.High,
                    Title = "Potential XSS Vulnerability",
                    Description = "Direct assignment to HTML content detected. This could lead to Cross-Site Scripting attacks.",
                    CodeSnippet = assignment.ToString(),
                    CweId = "CWE-79",
                    OwaspReference = "A03:2021-Injection",
                    CvssScore = 7.2,
                    RiskLevel = RiskLevel.High,
                    MitigationSteps = new List<string>
                    {
                        "Use HTML encoding for user input",
                        "Implement Content Security Policy (CSP)",
                        "Validate and sanitize all user inputs"
                    },
                    Evidence = new Dictionary<string, object>
                    {
                        ["AssignmentTarget"] = assignment.Left.ToString(),
                        ["UnsafeAssignment"] = true
                    }
                });
            }
        }

        return vulnerabilities;
    }

    private List<SecurityVulnerability> AnalyzePathTraversal(SyntaxNode root, string filePath)
    {
        var vulnerabilities = new List<SecurityVulnerability>();

        var invocations = root.DescendantNodes().OfType<InvocationExpressionSyntax>();

        foreach (var invocation in invocations)
        {
            var methodName = invocation.Expression.ToString();
            if (methodName.Contains("File.Open") || methodName.Contains("File.Read") ||
                methodName.Contains("Path.Combine") || methodName.Contains("Directory.GetFiles"))
            {
                var args = invocation.ArgumentList.Arguments;
                foreach (var arg in args)
                {
                    if (arg.Expression.ToString().Contains("..") ||
                        (arg.Expression is IdentifierNameSyntax && !IsValidated(arg.Expression.ToString())))
                    {
                        var lineNumber = invocation.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                        vulnerabilities.Add(new SecurityVulnerability
                        {
                            FilePath = filePath,
                            LineNumber = lineNumber,
                            StartColumn = invocation.Span.Start,
                            EndColumn = invocation.Span.End,
                            VulnerabilityType = OwaspVulnerability.PathTraversal,
                            Severity = OwaspSeverity.Medium,
                            Title = "Potential Path Traversal",
                            Description = "File system access with user-controlled path detected. This could allow directory traversal attacks.",
                            CodeSnippet = invocation.ToString(),
                            CweId = "CWE-22",
                            OwaspReference = "A01:2021-Broken Access Control",
                            CvssScore = 6.5,
                            RiskLevel = RiskLevel.Medium,
                            MitigationSteps = new List<string>
                            {
                                "Validate and canonicalize file paths",
                                "Use allowlists for permitted paths",
                                "Remove path traversal sequences (..)"
                            },
                            Evidence = new Dictionary<string, object>
                            {
                                ["Method"] = methodName,
                                ["HasPathTraversal"] = arg.Expression.ToString().Contains("..")
                            }
                        });
                    }
                }
            }
        }

        return vulnerabilities;
    }

    private List<SecurityVulnerability> AnalyzeInsecureDeserialization(SyntaxNode root, string filePath)
    {
        var vulnerabilities = new List<SecurityVulnerability>();

        var invocations = root.DescendantNodes().OfType<InvocationExpressionSyntax>();

        foreach (var invocation in invocations)
        {
            var methodName = invocation.Expression.ToString();
            if (methodName.Contains("Deserialize") || methodName.Contains("BinaryFormatter"))
            {
                var lineNumber = invocation.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                vulnerabilities.Add(new SecurityVulnerability
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    StartColumn = invocation.Span.Start,
                    EndColumn = invocation.Span.End,
                    VulnerabilityType = OwaspVulnerability.InsecureDeserialization,
                    Severity = OwaspSeverity.High,
                    Title = "Insecure Deserialization",
                    Description = "Unsafe deserialization detected. This could lead to remote code execution attacks.",
                    CodeSnippet = invocation.ToString(),
                    CweId = "CWE-502",
                    OwaspReference = "A08:2021-Software and Data Integrity Failures",
                    CvssScore = 8.1,
                    RiskLevel = RiskLevel.High,
                    MitigationSteps = new List<string>
                    {
                        "Use safe deserialization libraries",
                        "Validate deserialized data",
                        "Avoid BinaryFormatter for untrusted data"
                    },
                    Evidence = new Dictionary<string, object>
                    {
                        ["Method"] = methodName,
                        ["UnsafeDeserialization"] = true
                    }
                });
            }
        }

        return vulnerabilities;
    }

    private List<SecurityVulnerability> AnalyzeBrokenAuthentication(SyntaxNode root, string filePath)
    {
        var vulnerabilities = new List<SecurityVulnerability>();

        var methodDeclarations = root.DescendantNodes().OfType<MethodDeclarationSyntax>();

        foreach (var method in methodDeclarations)
        {
            var methodName = method.Identifier.Text.ToLower();
            if (methodName.Contains("login") || methodName.Contains("auth") || methodName.Contains("password"))
            {
                // Check for weak password validation
                var body = method.Body;
                if (body != null)
                {
                    var hasValidation = body.DescendantNodes().OfType<InvocationExpressionSyntax>()
                        .Any(i => i.Expression.ToString().Contains("Validate") ||
                                i.Expression.ToString().Contains("Check"));

                    if (!hasValidation)
                    {
                        var lineNumber = method.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                        vulnerabilities.Add(new SecurityVulnerability
                        {
                            FilePath = filePath,
                            LineNumber = lineNumber,
                            StartColumn = method.Span.Start,
                            EndColumn = method.Span.End,
                            VulnerabilityType = OwaspVulnerability.BrokenAuthentication,
                            Severity = OwaspSeverity.Medium,
                            Title = "Potential Weak Authentication",
                            Description = "Authentication method without apparent validation logic detected.",
                            CodeSnippet = method.Identifier.Text,
                            CweId = "CWE-287",
                            OwaspReference = "A07:2021-Identification and Authentication Failures",
                            CvssScore = 7.0,
                            RiskLevel = RiskLevel.Medium,
                            MitigationSteps = new List<string>
                            {
                                "Implement proper password validation",
                                "Use secure password hashing",
                                "Implement account lockout mechanisms"
                            },
                            Evidence = new Dictionary<string, object>
                            {
                                ["MethodName"] = methodName,
                                ["HasValidation"] = hasValidation
                            }
                        });
                    }
                }
            }
        }

        return vulnerabilities;
    }

    private List<SecurityVulnerability> AnalyzeInsecureCryptography(SyntaxNode root, string filePath)
    {
        var vulnerabilities = new List<SecurityVulnerability>();

        var objectCreations = root.DescendantNodes().OfType<ObjectCreationExpressionSyntax>();

        foreach (var creation in objectCreations)
        {
            var typeName = creation.Type.ToString();
            if (typeName.Contains("MD5") || typeName.Contains("SHA1") || typeName.Contains("DES"))
            {
                var lineNumber = creation.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                vulnerabilities.Add(new SecurityVulnerability
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    StartColumn = creation.Span.Start,
                    EndColumn = creation.Span.End,
                    VulnerabilityType = OwaspVulnerability.InsecureCryptography,
                    Severity = OwaspSeverity.Medium,
                    Title = "Weak Cryptographic Algorithm",
                    Description = $"Use of weak cryptographic algorithm '{typeName}' detected. This should be replaced with stronger algorithms.",
                    CodeSnippet = creation.ToString(),
                    CweId = "CWE-327",
                    OwaspReference = "A02:2021-Cryptographic Failures",
                    CvssScore = 6.8,
                    RiskLevel = RiskLevel.Medium,
                    MitigationSteps = new List<string>
                    {
                        "Use SHA-256 or higher for hashing",
                        "Use AES encryption instead of DES",
                        "Follow current cryptographic best practices"
                    },
                    Evidence = new Dictionary<string, object>
                    {
                        ["Algorithm"] = typeName,
                        ["IsWeak"] = true
                    }
                });
            }
        }

        return vulnerabilities;
    }

    private List<SecurityVulnerability> AnalyzeSensitiveDataExposure(SyntaxNode root, string filePath)
    {
        var vulnerabilities = new List<SecurityVulnerability>();

        var literals = root.DescendantNodes().OfType<LiteralExpressionSyntax>();

        foreach (var literal in literals)
        {
            var value = literal.Token.ValueText;
            if (IsPotentialSecret(value))
            {
                var lineNumber = literal.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                vulnerabilities.Add(new SecurityVulnerability
                {
                    FilePath = filePath,
                    LineNumber = lineNumber,
                    StartColumn = literal.Span.Start,
                    EndColumn = literal.Span.End,
                    VulnerabilityType = OwaspVulnerability.SensitiveDataExposure,
                    Severity = OwaspSeverity.Medium,
                    Title = "Potential Sensitive Data Exposure",
                    Description = "Hardcoded sensitive data detected in source code. This should be moved to configuration or secure storage.",
                    CodeSnippet = literal.ToString(),
                    CweId = "CWE-798",
                    OwaspReference = "A02:2021-Cryptographic Failures",
                    CvssScore = 6.5,
                    RiskLevel = RiskLevel.Medium,
                    MitigationSteps = new List<string>
                    {
                        "Move secrets to environment variables",
                        "Use secure configuration management",
                        "Implement proper secret management"
                    },
                    Evidence = new Dictionary<string, object>
                    {
                        ["DataType"] = DetectSecretType(value),
                        ["IsHardcoded"] = true
                    }
                });
            }
        }

        return vulnerabilities;
    }

    private void UpdateSummary(OwaspSummary summary, List<SecurityVulnerability> vulnerabilities)
    {
        summary.TotalVulnerabilities = vulnerabilities.Count;
        summary.FilesWithVulnerabilities = vulnerabilities.Select(v => v.FilePath).Distinct().Count();
        summary.CriticalVulnerabilities = vulnerabilities.Count(v => v.Severity == OwaspSeverity.Critical);
        summary.HighRiskVulnerabilities = vulnerabilities.Count(v => v.RiskLevel == RiskLevel.High || v.RiskLevel == RiskLevel.Critical);
        summary.OverallRiskScore = CalculateRiskScore(vulnerabilities);
        summary.RiskAssessment = GetRiskAssessment(summary.OverallRiskScore);

        foreach (var vulnerability in vulnerabilities)
        {
            if (!summary.VulnerabilitiesByType.ContainsKey(vulnerability.VulnerabilityType))
                summary.VulnerabilitiesByType[vulnerability.VulnerabilityType] = 0;
            summary.VulnerabilitiesByType[vulnerability.VulnerabilityType]++;

            if (!summary.VulnerabilitiesBySeverity.ContainsKey(vulnerability.Severity))
                summary.VulnerabilitiesBySeverity[vulnerability.Severity] = 0;
            summary.VulnerabilitiesBySeverity[vulnerability.Severity]++;

            if (!summary.VulnerabilitiesByRisk.ContainsKey(vulnerability.RiskLevel))
                summary.VulnerabilitiesByRisk[vulnerability.RiskLevel] = 0;
            summary.VulnerabilitiesByRisk[vulnerability.RiskLevel]++;
        }
    }

    private double CalculateRiskScore(List<SecurityVulnerability> vulnerabilities)
    {
        if (vulnerabilities.Count == 0) return 0.0;

        var totalScore = vulnerabilities.Sum(v => v.CvssScore * GetSeverityMultiplier(v.Severity));
        return Math.Min(totalScore / vulnerabilities.Count, 100.0);
    }

    private double GetSeverityMultiplier(OwaspSeverity severity)
    {
        return severity switch
        {
            OwaspSeverity.Info => 0.5,
            OwaspSeverity.Low => 1.0,
            OwaspSeverity.Medium => 2.0,
            OwaspSeverity.High => 3.0,
            OwaspSeverity.Critical => 5.0,
            _ => 1.0
        };
    }

    private string GetRiskAssessment(double score)
    {
        if (score >= 80) return "Critical";
        if (score >= 60) return "High";
        if (score >= 40) return "Medium";
        if (score >= 20) return "Low";
        return "Very Low";
    }

    private List<SecurityRecommendation> GenerateRecommendations(List<SecurityVulnerability> vulnerabilities)
    {
        var recommendations = new List<SecurityRecommendation>();

        if (vulnerabilities.Any(v => v.VulnerabilityType == OwaspVulnerability.SqlInjection))
        {
            recommendations.Add(new SecurityRecommendation
            {
                Priority = "critical",
                Action = "Implement parameterized queries and prepared statements for all SQL operations",
                ExpectedBenefit = "Prevents SQL injection attacks",
                Effort = "high",
                AffectedFiles = vulnerabilities.Where(v => v.VulnerabilityType == OwaspVulnerability.SqlInjection).Select(v => v.FilePath).Distinct().ToList(),
                RelatedVulnerabilities = new List<OwaspVulnerability> { OwaspVulnerability.SqlInjection }
            });
        }

        if (vulnerabilities.Any(v => v.VulnerabilityType == OwaspVulnerability.Xss))
        {
            recommendations.Add(new SecurityRecommendation
            {
                Priority = "high",
                Action = "Implement proper input validation and output encoding for all user inputs",
                ExpectedBenefit = "Prevents XSS attacks",
                Effort = "medium",
                AffectedFiles = vulnerabilities.Where(v => v.VulnerabilityType == OwaspVulnerability.Xss).Select(v => v.FilePath).Distinct().ToList(),
                RelatedVulnerabilities = new List<OwaspVulnerability> { OwaspVulnerability.Xss }
            });
        }

        if (vulnerabilities.Any(v => v.Severity == OwaspSeverity.Critical))
        {
            recommendations.Add(new SecurityRecommendation
            {
                Priority = "critical",
                Action = "Implement comprehensive security code review and penetration testing",
                ExpectedBenefit = "Identifies and fixes critical security vulnerabilities",
                Effort = "high",
                AffectedFiles = vulnerabilities.Where(v => v.Severity == OwaspSeverity.Critical).Select(v => v.FilePath).Distinct().ToList()
            });
        }

        if (vulnerabilities.Count(v => v.RiskLevel == RiskLevel.Critical) > 5)
        {
            recommendations.Add(new SecurityRecommendation
            {
                Priority = "critical",
                Action = "Conduct immediate security audit and implement security training for development team",
                ExpectedBenefit = "Reduces future security vulnerabilities and improves security awareness",
                Effort = "high"
            });
        }

        return recommendations;
    }

    private TaintAnalysisResult PerformTaintAnalysis(OwaspAnalysisOptions options)
    {
        // Placeholder implementation
        return new TaintAnalysisResult
        {
            Sources = new List<TaintSource>(),
            Sinks = new List<TaintSink>(),
            Flows = new List<TaintFlow>(),
            Propagations = new Dictionary<string, TaintPropagation>()
        };
    }

    private DataFlowGraph BuildDataFlowGraph(OwaspAnalysisOptions options)
    {
        // Placeholder implementation
        return new DataFlowGraph
        {
            Dependencies = new Dictionary<string, List<string>>(),
            VulnerablePaths = new List<DataFlowPath>()
        };
    }

    private bool IsPotentialSecret(string value)
    {
        if (value.Length < 8) return false;

        // Check for API keys, tokens, passwords
        if (Regex.IsMatch(value, @"^(sk|pk|xoxp|xoxb|ghp|Bearer)\w+", RegexOptions.IgnoreCase))
            return true;

        // Check for long hex strings (potential keys)
        if (Regex.IsMatch(value, @"^[a-f0-9]{32,}$", RegexOptions.IgnoreCase))
            return true;

        // Check for password-like strings
        if (value.Contains("password") || value.Contains("secret") || value.Contains("key"))
            return true;

        return false;
    }

    private string DetectSecretType(string value)
    {
        if (value.StartsWith("sk")) return "API Key";
        if (value.StartsWith("Bearer")) return "JWT Token";
        if (value.ToLower().Contains("password")) return "Password";
        return "Generic Secret";
    }

    private bool IsValidated(string variableName)
    {
        // Placeholder - would need more sophisticated analysis
        return variableName.Contains("Validated") || variableName.Contains("Sanitized");
    }

    private string GenerateSarifReport(OwaspSecurityResult result)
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
                            name = "LMCP OWASP Security Analyzer",
                            version = "1.0.0"
                        }
                    },
                    results = result.Vulnerabilities.Select(v => new
                    {
                        ruleId = v.VulnerabilityType.ToString(),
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
                        },
                        properties = new
                        {
                            cweId = v.CweId,
                            cvssScore = v.CvssScore,
                            riskLevel = v.RiskLevel
                        }
                    }).ToArray()
                }
            }
        };

        return System.Text.Json.JsonSerializer.Serialize(sarif, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    }

    private string GenerateOwaspReport(OwaspSecurityResult result)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("OWASP Security Analysis Report");
        sb.AppendLine("==============================");
        sb.AppendLine();
        sb.AppendLine($"Overall Risk Assessment: {result.Summary.RiskAssessment}");
        sb.AppendLine($"Risk Score: {result.Summary.OverallRiskScore:F1}/100");
        sb.AppendLine();
        sb.AppendLine("Summary:");
        sb.AppendLine($"- Total files analyzed: {result.Summary.TotalFilesAnalyzed}");
        sb.AppendLine($"- Total vulnerabilities: {result.Summary.TotalVulnerabilities}");
        sb.AppendLine($"- Critical vulnerabilities: {result.Summary.CriticalVulnerabilities}");
        sb.AppendLine($"- High risk vulnerabilities: {result.Summary.HighRiskVulnerabilities}");
        sb.AppendLine();
        sb.AppendLine("Vulnerabilities by OWASP Category:");
        foreach (var vuln in result.Summary.VulnerabilitiesByType)
        {
            sb.AppendLine($"- {vuln.Key}: {vuln.Value}");
        }
        sb.AppendLine();
        sb.AppendLine("Top Vulnerabilities:");
        foreach (var vuln in result.Vulnerabilities.OrderByDescending(v => v.CvssScore).Take(10))
        {
            sb.AppendLine($"[{vuln.Severity}] {vuln.Title} (CVSS: {vuln.CvssScore})");
            sb.AppendLine($"  File: {vuln.FilePath}:{vuln.LineNumber}");
            sb.AppendLine($"  CWE: {vuln.CweId} | OWASP: {vuln.OwaspReference}");
            sb.AppendLine();
        }

        if (result.Recommendations.Any())
        {
            sb.AppendLine("Security Recommendations:");
            foreach (var rec in result.Recommendations)
            {
                sb.AppendLine($"- [{rec.Priority.ToUpper()}] {rec.Action}");
                sb.AppendLine($"  Expected benefit: {rec.ExpectedBenefit}");
                sb.AppendLine($"  Effort: {rec.Effort}");
                if (rec.AffectedFiles.Any())
                {
                    sb.AppendLine($"  Affected files: {string.Join(", ", rec.AffectedFiles)}");
                }
                sb.AppendLine();
            }
        }

        return sb.ToString();
    }

    private string GenerateTextReport(OwaspSecurityResult result)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("OWASP Security Analysis Report");
        sb.AppendLine("==============================");
        sb.AppendLine();
        sb.AppendLine($"Risk Assessment: {result.Summary.RiskAssessment} ({result.Summary.OverallRiskScore:F1}/100)");
        sb.AppendLine();
        sb.AppendLine("Summary:");
        sb.AppendLine($"- Files analyzed: {result.Summary.TotalFilesAnalyzed}");
        sb.AppendLine($"- Total vulnerabilities: {result.Summary.TotalVulnerabilities}");
        sb.AppendLine($"- Critical: {result.Summary.CriticalVulnerabilities}");
        sb.AppendLine($"- High risk: {result.Summary.HighRiskVulnerabilities}");
        sb.AppendLine();
        sb.AppendLine("Vulnerabilities by type:");
        foreach (var type in result.Summary.VulnerabilitiesByType)
        {
            sb.AppendLine($"- {type.Key}: {type.Value}");
        }
        sb.AppendLine();
        sb.AppendLine("Critical Issues:");
        foreach (var vuln in result.Vulnerabilities.Where(v => v.Severity == OwaspSeverity.Critical).Take(5))
        {
            sb.AppendLine($"- {vuln.Title} in {Path.GetFileName(vuln.FilePath)}:{vuln.LineNumber}");
            sb.AppendLine($"  CVSS: {vuln.CvssScore}, Risk: {vuln.RiskLevel}");
            sb.AppendLine();
        }

        return sb.ToString();
    }
}