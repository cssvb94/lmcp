using System.Text.Json.Serialization;

namespace LMCP.Core.Models.Roslynator;

public class ScanSecretsOptions
{
    public List<string> IncludePatterns { get; set; } = new() { "*.cs", "*.js", "*.ts", "*.json", "*.xml", "*.config", "*.env" };
    public List<string> ExcludePatterns { get; set; } = new() { "*/bin/*", "*/obj/*", "*/node_modules/*" };
    public List<SecretType> SecretTypes { get; set; } = Enum.GetValues<SecretType>().ToList();
    public bool IncludeEntropyCheck { get; set; } = true;
    public double MinEntropyThreshold { get; set; } = 3.5;
}

public class AnalyzePatternsOptions
{
    public string TargetPath { get; set; } = ".";
    public List<string> CustomPatterns { get; set; } = new();
    public bool UseBuiltInPatterns { get; set; } = true;
    public List<SecretType> FocusTypes { get; set; } = new();
}

public class GenerateReportOptions
{
    public string TargetPath { get; set; } = ".";
    public string Format { get; set; } = "json"; // json, sarif, text
    public bool IncludeMaskedValues { get; set; } = false;
    public List<SecretSeverity> MinSeverity { get; set; } = new() { SecretSeverity.Low };
}

public class SecretsScanResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public List<SecretFinding> Findings { get; set; } = new();
    public SecretsSummary Summary { get; set; } = new();
    public List<Recommendation> Recommendations { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class SecretFinding
{
    public string FilePath { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public int StartColumn { get; set; }
    public int EndColumn { get; set; }
    public SecretType Type { get; set; }
    public string Value { get; set; } = string.Empty; // Masked or full depending on options
    public SecretSeverity Severity { get; set; }
    public double Entropy { get; set; }
    public string Context { get; set; } = string.Empty; // Surrounding code/context
    public string Recommendation { get; set; } = string.Empty;
}

public class SecretsSummary
{
    public int TotalFilesScanned { get; set; }
    public int TotalFindings { get; set; }
    public Dictionary<SecretType, int> FindingsByType { get; set; } = new();
    public Dictionary<SecretSeverity, int> FindingsBySeverity { get; set; } = new();
    public int HighRiskFindings { get; set; }
    public int FilesWithFindings { get; set; }
}

public enum SecretType
{
    ApiKey,
    Password,
    Token,
    Certificate,
    PrivateKey,
    ConnectionString,
    GenericSecret,
    CustomPattern
}

public enum SecretSeverity
{
    Low,
    Medium,
    High,
    Critical
}

public class PatternsAnalysisResult
{
    public bool Success { get; set; }
    public List<PatternMatch> Matches { get; set; } = new();
    public Dictionary<string, int> PatternStats { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class PatternMatch
{
    public string Pattern { get; set; } = string.Empty;
    public SecretType Type { get; set; }
    public int Matches { get; set; }
    public List<string> Examples { get; set; } = new();
}

public class SecretsReportResult
{
    public bool Success { get; set; }
    public string Format { get; set; } = string.Empty;
    public string ReportContent { get; set; } = string.Empty;
    public SecretsScanResult ScanData { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}