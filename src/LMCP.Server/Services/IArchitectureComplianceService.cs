using LMCP.Core.Models.Roslynator;

namespace LMCP.Server.Services;

/// <summary>
/// Service for analyzing architecture compliance and detecting violations
/// </summary>
public interface IArchitectureComplianceService
{
    Task<ArchitectureComplianceResult> CheckComplianceAsync(ArchitectureComplianceOptions options);
    Task<ArchitectureAnalysisResult> AnalyzeArchitectureAsync(ArchitectureAnalysisOptions options);
    Task<ArchitectureReportResult> GenerateArchitectureReportAsync(ArchitectureReportOptions options);
}