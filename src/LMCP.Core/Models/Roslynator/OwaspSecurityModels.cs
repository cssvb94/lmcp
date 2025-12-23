using System.Text.Json.Serialization;

namespace LMCP.Core.Models.Roslynator;

public class OwaspSecurityOptions
{
    public List<string> IncludePatterns { get; set; } = new() { "*.cs" };
    public List<string> ExcludePatterns { get; set; } = new() { "*/bin/*", "*/obj/*", "*/Test*" };
    public List<OwaspVulnerability> EnabledVulnerabilities { get; set; } = Enum.GetValues<OwaspVulnerability>().ToList();
    public bool IncludeDataFlowAnalysis { get; set; } = true;
    public bool IncludeTaintAnalysis { get; set; } = true;
    public int MaxVulnerabilitiesPerFile { get; set; } = 25;
    public Dictionary<string, string> CustomRules { get; set; } = new();
}

public class OwaspAnalysisOptions
{
    public string TargetPath { get; set; } = ".";
    public List<OwaspVulnerability> FocusVulnerabilities { get; set; } = new();
    public bool EnableDeepAnalysis { get; set; } = false;
    public List<string> EntryPoints { get; set; } = new();
    public Dictionary<string, RiskLevel> CustomRiskLevels { get; set; } = new();
}

public class OwaspReportOptions
{
    public string TargetPath { get; set; } = ".";
    public string Format { get; set; } = "json"; // json, html, sarif, owasp
    public bool IncludeCodeSnippets { get; set; } = true;
    public List<OwaspSeverity> MinSeverity { get; set; } = new() { OwaspSeverity.Info };
    public bool IncludeMitigationAdvice { get; set; } = true;
}

public class OwaspSecurityResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public List<SecurityVulnerability> Vulnerabilities { get; set; } = new();
    public OwaspSummary Summary { get; set; } = new();
    public List<SecurityRecommendation> Recommendations { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}

public class SecurityVulnerability
{
    public string FilePath { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public int StartColumn { get; set; }
    public int EndColumn { get; set; }
    public OwaspVulnerability VulnerabilityType { get; set; }
    public OwaspSeverity Severity { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CodeSnippet { get; set; } = string.Empty;
    public string CweId { get; set; } = string.Empty; // Common Weakness Enumeration ID
    public string OwaspReference { get; set; } = string.Empty;
    public double CvssScore { get; set; } // 0-10 scale
    public RiskLevel RiskLevel { get; set; }
    public List<string> MitigationSteps { get; set; } = new();
    public Dictionary<string, object> Evidence { get; set; } = new();
}

public class OwaspSummary
{
    public int TotalFilesAnalyzed { get; set; }
    public int TotalVulnerabilities { get; set; }
    public Dictionary<OwaspVulnerability, int> VulnerabilitiesByType { get; set; } = new();
    public Dictionary<OwaspSeverity, int> VulnerabilitiesBySeverity { get; set; } = new();
    public Dictionary<RiskLevel, int> VulnerabilitiesByRisk { get; set; } = new();
    public int CriticalVulnerabilities { get; set; }
    public int HighRiskVulnerabilities { get; set; }
    public int FilesWithVulnerabilities { get; set; }
    public double OverallRiskScore { get; set; } // 0-100 scale
    public string RiskAssessment { get; set; } = string.Empty; // Low, Medium, High, Critical
    public Dictionary<string, int> TopVulnerableCategories { get; set; } = new();
}

public class SecurityRecommendation
{
    public string Priority { get; set; } = "medium"; // low, medium, high, critical
    public string Action { get; set; } = string.Empty;
    public string ExpectedBenefit { get; set; } = string.Empty;
    public string Effort { get; set; } = "medium"; // low, medium, high
    public List<string> AffectedFiles { get; set; } = new();
    public List<OwaspVulnerability> RelatedVulnerabilities { get; set; } = new();
}

public class OwaspAnalysisResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public List<SecurityVulnerability> Vulnerabilities { get; set; } = new();
    public TaintAnalysisResult? TaintAnalysis { get; set; }
    public DataFlowGraph? DataFlowGraph { get; set; }
    public OwaspAnalysisMetrics Metrics { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class OwaspAnalysisMetrics
{
    public int TotalMethods { get; set; }
    public int TotalClasses { get; set; }
    public int EntryPoints { get; set; }
    public int TaintSources { get; set; }
    public int TaintSinks { get; set; }
    public double AnalysisCoverage { get; set; } // 0-100 percentage
}

public class TaintAnalysisResult
{
    public List<TaintSource> Sources { get; set; } = new();
    public List<TaintSink> Sinks { get; set; } = new();
    public List<TaintFlow> Flows { get; set; } = new();
    public Dictionary<string, TaintPropagation> Propagations { get; set; } = new();
}

public class TaintSource
{
    public string Location { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public OwaspVulnerability RelatedVulnerability { get; set; }
}

public class TaintSink
{
    public string Location { get; set; } = string.Empty;
    public string SinkType { get; set; } = string.Empty;
    public OwaspVulnerability RelatedVulnerability { get; set; }
}

public class TaintFlow
{
    public string Source { get; set; } = string.Empty;
    public string Sink { get; set; } = string.Empty;
    public List<string> Path { get; set; } = new();
    public OwaspVulnerability Vulnerability { get; set; }
}

public class TaintPropagation
{
    public string Method { get; set; } = string.Empty;
    public List<string> Parameters { get; set; } = new();
    public bool IsTainted { get; set; }
}

public class DataFlowGraph
{
    public Dictionary<string, List<string>> Dependencies { get; set; } = new();
    public List<DataFlowPath> VulnerablePaths { get; set; } = new();
}

public class DataFlowPath
{
    public List<string> Nodes { get; set; } = new();
    public OwaspVulnerability Vulnerability { get; set; }
    public double RiskScore { get; set; }
}



public class OwaspReportResult
{
    public bool Success { get; set; }
    public string Format { get; set; } = string.Empty;
    public string ReportContent { get; set; } = string.Empty;
    public OwaspSecurityResult SecurityData { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public enum OwaspVulnerability
{
    SqlInjection,
    CommandInjection,
    PathTraversal,
    Xss,
    Csrf,
    InsecureDeserialization,
    BrokenAuthentication,
    SensitiveDataExposure,
    XmlExternalEntity,
    BrokenAccessControl,
    SecurityMisconfiguration,
    InsufficientLogging,
    InsecureCryptography,
    UnvalidatedRedirects,
    RaceConditions,
    BufferOverflow,
    FormatStringVulnerability,
    IntegerOverflow,
    UseAfterFree,
    NullPointerDereference
}

public enum OwaspSeverity
{
    Info,
    Low,
    Medium,
    High,
    Critical
}

public enum RiskLevel
{
    Low,
    Medium,
    High,
    Critical
}