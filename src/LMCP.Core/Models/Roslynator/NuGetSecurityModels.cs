using LMCP.Core.Models.Roslynator;
public class NuGetSecurityScanResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public List<PackageInfo> Packages { get; set; } = new();
    public int VulnerablePackages { get; set; }
    public int TotalPackages { get; set; }
    public List<VulnerabilityInfo> Vulnerabilities { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class LicenseAuditResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public List<LicenseInfo> Licenses { get; set; } = new();
    public bool HasCompatibleLicenses { get; set; }
    public List<string> IncompatibleLicenses { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class SecurityAuditResult
{
    public bool Success { get; set; }
    public string TargetPath { get; set; } = string.Empty;
    public int TotalPackages { get; set; }
    public int VulnerablePackages { get; set; }
    public int CriticalVulnerabilities { get; set; }
    public List<DetailedVulnerability> DetailedVulnerabilities { get; set; } = new();
    public SecurityScore SecurityScore { get; set; } = new();
    public List<Recommendation> Recommendations { get; set; } = new();
    public TimeSpan ExecutionTime { get; set; }
}

public class PackageInfo
{
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public bool IsVulnerable { get; set; }
    public List<string> Vulnerabilities { get; set; } = new();
}

public class VulnerabilityInfo
{
    public string PackageName { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CveId { get; set; } = string.Empty;
    public double CvssScore { get; set; }
}

public class LicenseInfo
{
    public string PackageName { get; set; } = string.Empty;
    public string License { get; set; } = string.Empty;
    public bool IsCompatible { get; set; }
    public string CompatibilityReason { get; set; } = string.Empty;
}

public class DetailedVulnerability
{
    public string PackageName { get; set; } = string.Empty;
    public string VulnerabilityId { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public double CvssScore { get; set; }
    public string Description { get; set; } = string.Empty;
    public string PublishedDate { get; set; } = string.Empty;
    public List<string> AffectedVersions { get; set; } = new();
}

public class SecurityScore
{
    public int OverallScore { get; set; } // 0-100
    public string Grade { get; set; } = string.Empty; // A, B, C, D, F
    public Dictionary<string, int> SeverityBreakdown { get; set; } = new();
}