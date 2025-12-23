using System.Text.Json.Serialization;

namespace LMCP.Core.Models.Roslynator;

public class ComplexityOptions
{
    public int Threshold { get; set; } = 10;
    public bool IncludeCognitive { get; set; } = true;
    public bool IncludeMaintainability { get; set; } = true;
}

public class MaintainabilityOptions
{
    public int MinIndex { get; set; } = 60;
    public bool IncludeMetrics { get; set; } = true;
}

public class HotspotOptions
{
    public int ComplexityThreshold { get; set; } = 10;
    public int MaintainabilityThreshold { get; set; } = 60;
    public int MaxResults { get; set; } = 20;
}

public class ComplexityAnalysisResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public List<MethodComplexity> Methods { get; set; } = new();
    public ComplexitySummary Summary { get; set; } = new();
    public List<Recommendation> Recommendations { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class MethodComplexity
{
    public string MethodName { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public int CyclomaticComplexity { get; set; }
    public int CognitiveComplexity { get; set; }
    public ComplexitySeverity Severity { get; set; }
    public string Explanation { get; set; } = string.Empty;
}

public class ComplexitySummary
{
    public int TotalMethods { get; set; }
    public int ComplexMethods { get; set; }
    public double AverageComplexity { get; set; }
    public Dictionary<string, int> SeverityDistribution { get; set; } = new();
}

public class Recommendation
{
    public string Priority { get; set; } = "medium"; // low, medium, high, critical
    public string Action { get; set; } = string.Empty;
    public string ExpectedBenefit { get; set; } = string.Empty;
    public string Effort { get; set; } = "medium"; // low, medium, high
}

public enum ComplexitySeverity
{
    Low,
    Medium,
    High,
    Critical
}

public class MaintainabilityAnalysisResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public double MaintainabilityIndex { get; set; }
    public string Grade { get; set; } = string.Empty; // A, B, C, D, F
    public MaintainabilityMetrics Metrics { get; set; } = new();
    public List<Recommendation> Recommendations { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class MaintainabilityMetrics
{
    public int LinesOfCode { get; set; }
    public int CyclomaticComplexity { get; set; }
    public int Coupling { get; set; }
    public double DepthOfInheritance { get; set; }
}

public class HotspotAnalysisResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public List<ComplexityHotspot> Hotspots { get; set; } = new();
    public HotspotSummary Summary { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class ComplexityHotspot
{
    public string FilePath { get; set; } = string.Empty;
    public ComplexitySeverity Severity { get; set; }
    public List<string> Issues { get; set; } = new();
    public List<Recommendation> Recommendations { get; set; } = new();
    public string EstimatedEffort { get; set; } = "medium";
    public string ExpectedImpact { get; set; } = "moderate";
}

public class HotspotSummary
{
    public int TotalFiles { get; set; }
    public int ProblematicFiles { get; set; }
    public int CriticalIssues { get; set; }
    public int ActionableItems { get; set; }
}