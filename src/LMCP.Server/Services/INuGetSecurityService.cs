using LMCP.Core.Models.Roslynator;

namespace LMCP.Server.Services;

/// <summary>
/// Service for analyzing NuGet package security and vulnerabilities
/// </summary>
public interface INuGetSecurityService
{
    Task<NuGetSecurityScanResult> ScanDependenciesAsync(string projectPath);
    Task<LicenseAuditResult> CheckLicensesAsync(string projectPath);
    Task<SecurityAuditResult> AuditDependenciesAsync(string projectPath);
}