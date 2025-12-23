using LMCP.Core.Models.Roslynator;

namespace LMCP.Server.Services;

/// <summary>
/// Service for analyzing OWASP security vulnerabilities in code
/// </summary>
public interface IOwaspSecurityService
{
    Task<OwaspSecurityResult> AnalyzeSecurityAsync(OwaspSecurityOptions options);
    Task<OwaspAnalysisResult> PerformDeepAnalysisAsync(OwaspAnalysisOptions options);
    Task<OwaspReportResult> GenerateSecurityReportAsync(OwaspReportOptions options);
}