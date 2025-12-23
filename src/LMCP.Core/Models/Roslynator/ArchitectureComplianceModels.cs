using System.Text.Json.Serialization;

namespace LMCP.Core.Models.Roslynator;

public class ArchitectureComplianceOptions
{
    public List<string> IncludePatterns { get; set; } = new() { "*.cs" };
    public List<string> ExcludePatterns { get; set; } = new() { "*/bin/*", "*/obj/*", "*/Test*" };
    public List<ArchitectureRule> EnabledRules { get; set; } = Enum.GetValues<ArchitectureRule>().ToList();
    public Dictionary<string, string> LayerMappings { get; set; } = new();
    public bool IncludeDependencyAnalysis { get; set; } = true;
    public int MaxViolationsPerFile { get; set; } = 20;
}

public class ArchitectureAnalysisOptions
{
    public string TargetPath { get; set; } = ".";
    public List<ArchitectureRule> FocusRules { get; set; } = new();
    public bool GenerateDependencyGraph { get; set; } = false;
    public string OutputFormat { get; set; } = "summary";
}

public class ArchitectureReportOptions
{
    public string TargetPath { get; set; } = ".";
    public string Format { get; set; } = "json"; // json, html, text, sarif
    public bool IncludeDependencyGraph { get; set; } = false;
    public List<ArchitectureSeverity> MinSeverity { get; set; } = new() { ArchitectureSeverity.Low };
}

public class ArchitectureComplianceResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public List<ArchitectureViolation> Violations { get; set; } = new();
    public ArchitectureSummary Summary { get; set; } = new();
    public List<ComplianceRecommendation> Recommendations { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class ArchitectureViolation
{
    public string FilePath { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public ArchitectureRule Rule { get; set; }
    public ArchitectureSeverity Severity { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ViolatingCode { get; set; } = string.Empty;
    public string ExpectedPattern { get; set; } = string.Empty;
    public string ActualPattern { get; set; } = string.Empty;
    public double RiskScore { get; set; }
}

public class ArchitectureSummary
{
    public int TotalFilesAnalyzed { get; set; }
    public int TotalViolations { get; set; }
    public Dictionary<ArchitectureRule, int> ViolationsByRule { get; set; } = new();
    public Dictionary<ArchitectureSeverity, int> ViolationsBySeverity { get; set; } = new();
    public Dictionary<string, int> ViolationsByCategory { get; set; } = new();
    public int CriticalViolations { get; set; }
    public int FilesWithViolations { get; set; }
    public double ComplianceScore { get; set; } // 0-100
    public string ComplianceLevel { get; set; } = string.Empty; // Excellent, Good, Fair, Poor
}

public class ComplianceRecommendation
{
    public string Priority { get; set; } = "medium";
    public string Action { get; set; } = string.Empty;
    public string ExpectedBenefit { get; set; } = string.Empty;
    public string Effort { get; set; } = "medium";
    public List<string> AffectedFiles { get; set; } = new();
}

public class ArchitectureAnalysisResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public List<ArchitectureViolation> Violations { get; set; } = new();
    public DependencyGraph? DependencyGraph { get; set; }
    public AnalysisMetrics Metrics { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class DependencyGraph
{
    public Dictionary<string, List<string>> Dependencies { get; set; } = new();
    public Dictionary<string, string> LayerMappings { get; set; } = new();
    public List<CircularDependency> CircularDependencies { get; set; } = new();
}

public class CircularDependency
{
    public List<string> InvolvedTypes { get; set; } = new();
    public string Description { get; set; } = string.Empty;
}

public class AnalysisMetrics
{
    public int TotalTypes { get; set; }
    public int TotalDependencies { get; set; }
    public int LayerViolations { get; set; }
    public double AverageDependenciesPerType { get; set; }
}

public class ArchitectureReportResult
{
    public bool Success { get; set; }
    public string Format { get; set; } = string.Empty;
    public string ReportContent { get; set; } = string.Empty;
    public ArchitectureComplianceResult ComplianceData { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public enum ArchitectureRule
{
    LayerViolation,
    CircularDependency,
    ForbiddenDependency,
    MissingAbstraction,
    ImproperInheritance,
    ViolatesSOLID,
    IncorrectNamingConvention,
    MissingDocumentation,
    LargeClass,
    GodObject,
    TightCoupling,
    InconsistentPatterns
}

public enum ArchitectureSeverity
{
    Low,
    Medium,
    High,
    Critical
}