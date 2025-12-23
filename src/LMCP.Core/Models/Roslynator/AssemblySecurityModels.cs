using System.Reflection;

namespace LMCP.Core.Models.Roslynator;

public class AssemblyAnalysisResult
{
    public bool Success { get; set; }
    public string AssemblyPath { get; set; } = string.Empty;
    public List<SecurityIssue> SecurityIssues { get; set; } = new();
    public HardeningStatus HardeningStatus { get; set; } = new();
    public ManifestAuditResult ManifestAudit { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class SecurityIssue
{
    public string Type { get; set; } = string.Empty; // Reflection, UnsafeCode, FileAccess, etc.
    public string Severity { get; set; } = string.Empty; // Critical, High, Medium, Low
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty; // Method, class, or general
    public string Recommendation { get; set; } = string.Empty;
    public string CvssScore { get; set; } = string.Empty; // If applicable
}

public class HardeningStatus
{
    public bool IsHardened { get; set; }
    public List<string> AppliedHardening { get; set; } = new();
    public List<string> MissingHardening { get; set; } = new();
    public Dictionary<string, bool> CompilerFlags { get; set; } = new();
}

public class ManifestAuditResult
{
    public bool Success { get; set; }
    public List<ManifestIssue> Issues { get; set; } = new();
    public List<ManifestAttribute> SecurityAttributes { get; set; } = new();
}

public class ManifestIssue
{
    public string Type { get; set; } = string.Empty; // MissingAttribute, WeakPermission, etc.
    public string Severity { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
}

public class ManifestAttribute
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public bool IsSecurityRelated { get; set; }
}