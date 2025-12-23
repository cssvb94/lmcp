using System.Text.Json.Serialization;

namespace LMCP.Core.Models.Roslynator;

public class ProfilePerformanceOptions
{
    public string TargetPath { get; set; } = ".";
    public List<string> IncludePatterns { get; set; } = new() { "*.cs" };
    public List<string> ExcludePatterns { get; set; } = new() { "*/bin/*", "*/obj/*", "*/Test*" };
    public List<PerformanceRule> EnabledRules { get; set; } = Enum.GetValues<PerformanceRule>().ToList();
    public bool IncludeAsyncAnalysis { get; set; } = true;
    public bool IncludeMemoryAnalysis { get; set; } = true;
    public int MaxIssuesPerFile { get; set; } = 50;
}

public class PerformanceAnalyzePatternsOptions
{
    public string TargetPath { get; set; } = ".";
    public List<string> CustomPatterns { get; set; } = new();
    public bool UseBuiltInPatterns { get; set; } = true;
    public List<PerformanceRule> FocusRules { get; set; } = new();
}

public class AnalyzeHotspotsOptions
{
    public string TargetPath { get; set; } = ".";
    public int TopCount { get; set; } = 10;
    public List<PerformanceRule> FocusRules { get; set; } = new();
    public bool IncludeFileMetrics { get; set; } = true;
}

public class GeneratePerformanceReportOptions
{
    public string TargetPath { get; set; } = ".";
    public string Format { get; set; } = "json"; // json, html, text
    public bool IncludeCodeSnippets { get; set; } = true;
    public List<PerformanceSeverity> MinSeverity { get; set; } = new() { PerformanceSeverity.Low };
}

public class PerformanceProfilingResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public List<PerformanceIssue> Issues { get; set; } = new();
    public PerformanceSummary Summary { get; set; } = new();
    public List<Recommendation> Recommendations { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class PerformanceIssue
{
    public string FilePath { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public int StartColumn { get; set; }
    public int EndColumn { get; set; }
    public PerformanceRule Rule { get; set; }
    public PerformanceSeverity Severity { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CodeSnippet { get; set; } = string.Empty;
    public string Suggestion { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public double EstimatedImpact { get; set; } // 0-10 scale
}

public class PerformanceSummary
{
    public int TotalFilesAnalyzed { get; set; }
    public int TotalIssues { get; set; }
    public Dictionary<PerformanceRule, int> IssuesByRule { get; set; } = new();
    public Dictionary<PerformanceSeverity, int> IssuesBySeverity { get; set; } = new();
    public Dictionary<string, int> IssuesByCategory { get; set; } = new();
    public int CriticalIssues { get; set; }
    public int FilesWithIssues { get; set; }
    public double AverageIssuesPerFile { get; set; }
}

public class PerformanceHotspotAnalysisResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public List<PerformanceHotspot> Hotspots { get; set; } = new();
    public PerformanceHotspotSummary Summary { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class PerformanceHotspot
{
    public string FilePath { get; set; } = string.Empty;
    public PerformanceRule PrimaryRule { get; set; }
    public int IssueCount { get; set; }
    public PerformanceSeverity HighestSeverity { get; set; }
    public double RiskScore { get; set; } // 0-100 scale
    public List<string> TopIssues { get; set; } = new();
    public string RiskLevel { get; set; } = string.Empty; // Low, Medium, High, Critical
}

public class PerformanceHotspotSummary
{
    public int TotalHotspots { get; set; }
    public int HighRiskHotspots { get; set; }
    public int CriticalHotspots { get; set; }
    public double AverageRiskScore { get; set; }
    public Dictionary<string, int> HotspotsByRiskLevel { get; set; } = new();
}


public enum PerformanceRule
{
    InefficientLoop,
    ExpensiveOperationInLoop,
    UnnecessaryToString,
    StringConcatenationInLoop,
    BoxingAllocation,
    LargeStruct,
    AsyncVoidMethod,
    FireAndForgetAsync,
    LINQMultipleEnumeration,
    CollectionModificationDuringIteration,
    ExceptionInLoop,
    RecursiveCall,
    MemoryLeakPotential,
    InefficientCollectionUsage,
    RegexCompilation,
    ThreadBlockingCall
}

public enum PerformanceSeverity
{
    Low,
    Medium,
    High,
    Critical
}

public class PerformanceReportResult
{
    public bool Success { get; set; }
    public string Format { get; set; } = string.Empty;
    public string ReportContent { get; set; } = string.Empty;
    public PerformanceProfilingResult ProfilingData { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}