using LMCP.Core.Models.Roslynator;

namespace LMCP.Server.Services;

/// <summary>
/// Service for analyzing .NET assemblies for security vulnerabilities
/// </summary>
public interface IAssemblySecurityService
{
    Task<AssemblyAnalysisResult> AnalyzeAssemblyAsync(string assemblyPath);
    Task<HardeningStatus> CheckHardeningAsync(string assemblyPath);
    Task<ManifestAuditResult> AuditManifestAsync(string assemblyPath);
}