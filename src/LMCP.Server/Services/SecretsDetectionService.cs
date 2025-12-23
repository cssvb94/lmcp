using Microsoft.Extensions.Logging;
using LMCP.Core.Models.Roslynator;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Text;

namespace LMCP.Server.Services;

/// <summary>
/// Service for detecting secrets and sensitive information in codebases
/// </summary>
public class SecretsDetectionService : ISecretsDetectionService
{
    private readonly ILogger<SecretsDetectionService> _logger;
    private readonly Dictionary<SecretType, List<Regex>> _builtInPatterns;

    public SecretsDetectionService(ILogger<SecretsDetectionService> logger)
    {
        _logger = logger;
        _builtInPatterns = InitializeBuiltInPatterns();
    }

    public async Task<SecretsScanResult> ScanSecretsAsync(ScanSecretsOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("🔍 Starting secrets scan for path: {TargetPath}", options.IncludePatterns);

        try
        {
            var result = new SecretsScanResult
            {
                Success = true,
                TargetPath = string.Join(", ", options.IncludePatterns),
                Findings = new List<SecretFinding>(),
                Summary = new SecretsSummary(),
                Recommendations = new List<Recommendation>()
            };

            // Get files to scan
            var filesToScan = GetFilesToScan(options);
            result.Summary.TotalFilesScanned = filesToScan.Count;

            foreach (var file in filesToScan)
            {
                var findings = await ScanFileAsync(file, options);
                result.Findings.AddRange(findings);
            }

            // Update summary
            UpdateSummary(result.Summary, result.Findings);

            // Generate recommendations
            result.Recommendations = GenerateRecommendations(result.Findings);

            result.ExecutionTime = stopwatch.Elapsed;
            _logger.LogInformation("✅ Secrets scan completed. Found {Count} potential secrets in {Files} files",
                result.Findings.Count, result.Summary.FilesWithFindings);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error during secrets scan");
            return new SecretsScanResult
            {
                Success = false,
                TargetPath = string.Join(", ", options.IncludePatterns),
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<PatternsAnalysisResult> AnalyzePatternsAsync(AnalyzePatternsOptions options)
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

            var allPatterns = GetAllPatterns(options);

            // Create scan options for analysis
            var defaultPatterns = new List<string> { "*.cs", "*.js", "*.ts", "*.json", "*.xml", "*.config", "*.env" };

            // If target path is a directory, prepend it to patterns
            var targetPath = options.TargetPath;
            if (Directory.Exists(targetPath) && !targetPath.EndsWith("/"))
                targetPath += "/";
            if (Directory.Exists(targetPath))
            {
                defaultPatterns = defaultPatterns.Select(p => targetPath + p).ToList();
            }

            var scanOptions = new ScanSecretsOptions
            {
                IncludePatterns = defaultPatterns,
                ExcludePatterns = new List<string> { "*/bin/*", "*/obj/*", "*/node_modules/*" },
                SecretTypes = options.FocusTypes.Any() ? options.FocusTypes : Enum.GetValues<SecretType>().ToList(),
                IncludeEntropyCheck = false, // Don't check entropy for pattern analysis
                MinEntropyThreshold = 0
            };

            // Get files to analyze
            var filesToAnalyze = GetFilesToScan(scanOptions);
            _logger.LogDebug("Found {Count} files for pattern analysis", filesToAnalyze.Count);

            var patternMatchCounts = new Dictionary<string, (int count, List<string> examples)>();

            foreach (var file in filesToAnalyze)
            {
                await AnalyzeFilePatternsAsync(file, allPatterns, patternMatchCounts);
            }

            // Build results
            foreach (var (type, patterns) in allPatterns)
            {
                foreach (var regex in patterns)
                {
                    var patternKey = regex.ToString();
                    var (count, examples) = patternMatchCounts.GetValueOrDefault(patternKey, (0, new List<string>()));

                    var match = new PatternMatch
                    {
                        Pattern = patternKey,
                        Type = type,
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

    public async Task<SecretsReportResult> GenerateReportAsync(GenerateReportOptions options)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("📋 Generating secrets report in {Format} format", options.Format);

        try
        {
            // Perform a scan to generate report data
            var defaultPatterns = new List<string> { "*.cs", "*.js", "*.ts", "*.json", "*.xml", "*.config", "*.env" };

            // If target path is a directory, prepend it to patterns
            var targetPath = options.TargetPath;
            if (Directory.Exists(targetPath) && !targetPath.EndsWith("/"))
                targetPath += "/";
            if (Directory.Exists(targetPath))
            {
                defaultPatterns = defaultPatterns.Select(p => targetPath + p).ToList();
            }

            var scanOptions = new ScanSecretsOptions
            {
                IncludePatterns = defaultPatterns,
                ExcludePatterns = new List<string> { "*/bin/*", "*/obj/*", "*/node_modules/*" },
                SecretTypes = Enum.GetValues<SecretType>().ToList(),
                IncludeEntropyCheck = true,
                MinEntropyThreshold = 3.5
            };

            var scanResult = await ScanSecretsAsync(scanOptions);

            string reportContent;
            switch (options.Format.ToLower())
            {
                case "json":
                    reportContent = System.Text.Json.JsonSerializer.Serialize(scanResult, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                    break;
                case "sarif":
                    reportContent = GenerateSarifReport(scanResult);
                    break;
                default:
                    reportContent = GenerateTextReport(scanResult);
                    break;
            }

            var result = new SecretsReportResult
            {
                Success = scanResult.Success,
                Format = options.Format,
                ReportContent = reportContent,
                ScanData = scanResult,
                ExecutionTime = stopwatch.Elapsed
            };

            _logger.LogInformation("✅ Report generation completed: {Format} format, {Size} chars", options.Format, reportContent.Length);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error generating report");
            return new SecretsReportResult
            {
                Success = false,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    private string GenerateSarifReport(SecretsScanResult scanResult)
    {
        // Basic SARIF format implementation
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
                            name = "LMCP Secrets Detection",
                            version = "1.0.0"
                        }
                    },
                    results = scanResult.Findings.Select(f => new
                    {
                        ruleId = f.Type.ToString(),
                        level = f.Severity.ToString().ToLower(),
                        message = new { text = $"Found {f.Type} with severity {f.Severity}" },
                        locations = new[]
                        {
                            new
                            {
                                physicalLocation = new
                                {
                                    artifactLocation = new { uri = f.FilePath },
                                    region = new { startLine = f.LineNumber }
                                }
                            }
                        }
                    }).ToArray()
                }
            }
        };

        return System.Text.Json.JsonSerializer.Serialize(sarif, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    }

    private string GenerateTextReport(SecretsScanResult scanResult)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("LMCP Secrets Detection Report");
        sb.AppendLine("============================");
        sb.AppendLine();
        sb.AppendLine($"Scan Summary:");
        sb.AppendLine($"- Total files scanned: {scanResult.Summary.TotalFilesScanned}");
        sb.AppendLine($"- Total findings: {scanResult.Summary.TotalFindings}");
        sb.AppendLine($"- High risk findings: {scanResult.Summary.HighRiskFindings}");
        sb.AppendLine();
        sb.AppendLine("Findings by type:");
        foreach (var (type, count) in scanResult.Summary.FindingsByType)
        {
            sb.AppendLine($"- {type}: {count}");
        }
        sb.AppendLine();
        sb.AppendLine("Findings by severity:");
        foreach (var (severity, count) in scanResult.Summary.FindingsBySeverity)
        {
            sb.AppendLine($"- {severity}: {count}");
        }
        sb.AppendLine();
        sb.AppendLine("Detailed Findings:");
        foreach (var finding in scanResult.Findings)
        {
            sb.AppendLine($"- {finding.FilePath}:{finding.LineNumber} - {finding.Type} ({finding.Severity})");
            sb.AppendLine($"  Value: {finding.Value}");
            sb.AppendLine($"  Recommendation: {finding.Recommendation}");
            sb.AppendLine();
        }

        if (scanResult.Recommendations.Any())
        {
            sb.AppendLine("Recommendations:");
            foreach (var rec in scanResult.Recommendations)
            {
                sb.AppendLine($"- {rec.Action} ({rec.Priority} priority)");
            }
        }

        return sb.ToString();
    }

    private List<string> GetFilesToScan(ScanSecretsOptions options)
    {
        var files = new List<string>();

        foreach (var pattern in options.IncludePatterns)
        {
            try
            {
                if (pattern.Contains("*"))
                {
                    // Handle glob patterns like "*.cs"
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
                    // Direct file path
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
        // Simple exclusion check
        return filePath.Contains(excludePattern.TrimStart('*').TrimEnd('*'));
    }

    private bool MatchesPattern(string path, string pattern)
    {
        // Simple pattern matching - in real app use regex or proper glob
        return path.Contains(pattern.Replace("*", "").Replace("/", Path.DirectorySeparatorChar.ToString()));
    }

    private async Task<List<SecretFinding>> ScanFileAsync(string filePath, ScanSecretsOptions options)
    {
        var findings = new List<SecretFinding>();

        try
        {
            // Skip binary files
            if (IsBinaryFile(filePath))
                return findings;

            var content = await File.ReadAllTextAsync(filePath);
            var lines = content.Split('\n');

            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var lineFindings = ScanLine(filePath, i + 1, line, options);
                findings.AddRange(lineFindings);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error scanning file {FilePath}", filePath);
        }

        return findings;
    }

    private async Task AnalyzeFilePatternsAsync(string filePath, Dictionary<SecretType, List<Regex>> patterns, Dictionary<string, (int, List<string>)> patternMatchCounts)
    {
        try
        {
            if (IsBinaryFile(filePath))
                return;

            var content = await File.ReadAllTextAsync(filePath);

            foreach (var (type, regexes) in patterns)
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

                        // Add masked examples
                        foreach (Match match in matches)
                        {
                            if (examples.Count < 5) // Limit examples per pattern
                            {
                                examples.Add(MaskSecret(match.Value));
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

    private List<SecretFinding> ScanLine(string filePath, int lineNumber, string line, ScanSecretsOptions options)
    {
        var findings = new List<SecretFinding>();

        foreach (var type in options.SecretTypes)
        {
            if (_builtInPatterns.TryGetValue(type, out var patterns))
            {
                foreach (var regex in patterns)
                {
                    var matches = regex.Matches(line);
                    foreach (Match match in matches)
                    {
                        var value = match.Value;
                        var entropy = options.IncludeEntropyCheck ? CalculateEntropy(value) : 0;

                        if (!options.IncludeEntropyCheck || entropy >= options.MinEntropyThreshold)
                        {
                            var finding = new SecretFinding
                            {
                                FilePath = filePath,
                                LineNumber = lineNumber,
                                StartColumn = match.Index + 1,
                                EndColumn = match.Index + match.Length + 1,
                                Type = type,
                                Value = MaskSecret(value),
                                Severity = DetermineSeverity(type, value, entropy),
                                Entropy = entropy,
                                Context = GetContext(line, match.Index, match.Length),
                                Recommendation = GetRecommendation(type)
                            };
                            findings.Add(finding);
                        }
                    }
                }
            }
        }

        return findings;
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

    private double CalculateEntropy(string input)
    {
        if (string.IsNullOrEmpty(input)) return 0;

        var charCounts = new Dictionary<char, int>();
        foreach (var c in input)
        {
            if (charCounts.ContainsKey(c))
                charCounts[c]++;
            else
                charCounts[c] = 1;
        }

        double entropy = 0;
        int length = input.Length;
        foreach (var count in charCounts.Values)
        {
            double p = (double)count / length;
            entropy -= p * Math.Log2(p);
        }

        return entropy;
    }

    private string MaskSecret(string value)
    {
        if (value.Length <= 8) return new string('*', value.Length);
        return value.Substring(0, 4) + new string('*', value.Length - 8) + value.Substring(value.Length - 4);
    }

    private SecretSeverity DetermineSeverity(SecretType type, string value, double entropy)
    {
        // Determine severity based on type and entropy
        switch (type)
        {
            case SecretType.PrivateKey:
            case SecretType.Certificate:
                return SecretSeverity.Critical;
            case SecretType.Password:
            case SecretType.ApiKey:
                return entropy > 4.0 ? SecretSeverity.High : SecretSeverity.Medium;
            case SecretType.Token:
                return SecretSeverity.Medium;
            default:
                return entropy > 4.0 ? SecretSeverity.Medium : SecretSeverity.Low;
        }
    }

    private string GetContext(string line, int matchIndex, int matchLength)
    {
        const int contextLength = 50;
        var start = Math.Max(0, matchIndex - contextLength / 2);
        var end = Math.Min(line.Length, matchIndex + matchLength + contextLength / 2);
        return line.Substring(start, end - start);
    }

    private string GetRecommendation(SecretType type)
    {
        return type switch
        {
            SecretType.ApiKey => "Move API keys to environment variables or secure key vault",
            SecretType.Password => "Use hashed passwords and never store plaintext passwords",
            SecretType.Token => "Rotate tokens regularly and use short-lived tokens when possible",
            SecretType.PrivateKey => "Store private keys in secure key management systems",
            SecretType.Certificate => "Ensure certificates are properly managed and rotated",
            _ => "Review and remove sensitive information from code"
        };
    }

    private void UpdateSummary(SecretsSummary summary, List<SecretFinding> findings)
    {
        summary.TotalFindings = findings.Count;
        summary.FilesWithFindings = findings.Select(f => f.FilePath).Distinct().Count();
        summary.HighRiskFindings = findings.Count(f => f.Severity == SecretSeverity.High || f.Severity == SecretSeverity.Critical);

        foreach (var finding in findings)
        {
            if (!summary.FindingsByType.ContainsKey(finding.Type))
                summary.FindingsByType[finding.Type] = 0;
            summary.FindingsByType[finding.Type]++;

            if (!summary.FindingsBySeverity.ContainsKey(finding.Severity))
                summary.FindingsBySeverity[finding.Severity] = 0;
            summary.FindingsBySeverity[finding.Severity]++;
        }
    }

    private List<Recommendation> GenerateRecommendations(List<SecretFinding> findings)
    {
        var recommendations = new List<Recommendation>();

        if (findings.Any(f => f.Severity == SecretSeverity.Critical))
        {
            recommendations.Add(new Recommendation
            {
                Priority = "critical",
                Action = "Immediately remove all critical severity secrets from codebase",
                ExpectedBenefit = "Prevent potential security breaches",
                Effort = "high"
            });
        }

        if (findings.Any(f => f.Type == SecretType.ApiKey))
        {
            recommendations.Add(new Recommendation
            {
                Priority = "high",
                Action = "Implement environment variable configuration for API keys",
                ExpectedBenefit = "Reduce risk of API key exposure",
                Effort = "medium"
            });
        }

        if (findings.Count > 10)
        {
            recommendations.Add(new Recommendation
            {
                Priority = "medium",
                Action = "Implement automated secrets scanning in CI/CD pipeline",
                ExpectedBenefit = "Catch secrets before they reach production",
                Effort = "medium"
            });
        }

        return recommendations;
    }

    private Dictionary<SecretType, List<Regex>> InitializeBuiltInPatterns()
    {
        return new Dictionary<SecretType, List<Regex>>
        {
            [SecretType.ApiKey] = new List<Regex>
            {
                new Regex(@"\b(?:api[_-]?key|apikey)\s*[=:]\s*['""]?([A-Za-z0-9_\-]{20,})['""]?", RegexOptions.IgnoreCase),
                new Regex(@"\b(?:sk|pk|xoxp|xoxb)-\w+", RegexOptions.IgnoreCase), // Slack, Stripe patterns
            },
            [SecretType.Password] = new List<Regex>
            {
                new Regex(@"\b(?:password|passwd|pwd)\s*[=:]\s*['""]?([^'""]{8,})['""]?", RegexOptions.IgnoreCase),
            },
            [SecretType.Token] = new List<Regex>
            {
                new Regex(@"\beyJ[A-Za-z0-9_\-]*\.[A-Za-z0-9_\-]*\.([A-Za-z0-9_\-]*)\b", RegexOptions.IgnoreCase), // JWT
                new Regex(@"\bbearer\s+[A-Za-z0-9_\-]{20,}\b", RegexOptions.IgnoreCase),
            },
            [SecretType.Certificate] = new List<Regex>
            {
                new Regex(@"-----BEGIN CERTIFICATE-----[\s\S]*?-----END CERTIFICATE-----", RegexOptions.IgnoreCase),
            },
            [SecretType.PrivateKey] = new List<Regex>
            {
                new Regex(@"-----BEGIN (?:RSA )?PRIVATE KEY-----[\s\S]*?-----END (?:RSA )?PRIVATE KEY-----", RegexOptions.IgnoreCase),
            },
            [SecretType.ConnectionString] = new List<Regex>
            {
                new Regex(@"\b(?:connection[_-]?string|connstr)\s*[=:]\s*['""]?([^'""]*password[^'""]*)['""]?", RegexOptions.IgnoreCase),
            },
            [SecretType.GenericSecret] = new List<Regex>
            {
                new Regex(@"\b(?:secret|token|key)\s*[=:]\s*['""]?([A-Za-z0-9_\-]{16,})['""]?", RegexOptions.IgnoreCase),
            }
        };
    }

    private Dictionary<SecretType, List<Regex>> GetAllPatterns(AnalyzePatternsOptions options)
    {
        var patterns = new Dictionary<SecretType, List<Regex>>(_builtInPatterns);

        if (options.UseBuiltInPatterns)
        {
            // Already included
        }

        if (options.CustomPatterns.Any())
        {
            if (!patterns.ContainsKey(SecretType.CustomPattern))
                patterns[SecretType.CustomPattern] = new List<Regex>();

            foreach (var pattern in options.CustomPatterns)
            {
                try
                {
                    patterns[SecretType.CustomPattern].Add(new Regex(pattern, RegexOptions.IgnoreCase));
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Invalid custom pattern: {Pattern}", pattern);
                }
            }
        }

        if (options.FocusTypes.Any())
        {
            var filtered = new Dictionary<SecretType, List<Regex>>();
            foreach (var type in options.FocusTypes)
            {
                if (patterns.TryGetValue(type, out var typePatterns))
                    filtered[type] = typePatterns;
            }
            return filtered;
        }

        return patterns;
    }
}