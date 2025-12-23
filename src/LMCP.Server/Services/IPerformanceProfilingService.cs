using LMCP.Core.Models.Roslynator;

namespace LMCP.Server.Services;

/// <summary>
/// Service for analyzing code performance and identifying bottlenecks
/// </summary>
public interface IPerformanceProfilingService
{
    Task<PerformanceProfilingResult> ProfilePerformanceAsync(ProfilePerformanceOptions options);
    Task<PatternsAnalysisResult> AnalyzePatternsAsync(PerformanceAnalyzePatternsOptions options);
    Task<PerformanceHotspotAnalysisResult> AnalyzeHotspotsAsync(AnalyzeHotspotsOptions options);
    Task<PerformanceReportResult> GenerateReportAsync(GeneratePerformanceReportOptions options);
}