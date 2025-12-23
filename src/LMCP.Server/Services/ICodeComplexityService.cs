using LMCP.Core.Models.Roslynator;

namespace LMCP.Server.Services;

/// <summary>
/// Service for analyzing code complexity metrics
/// </summary>
public interface ICodeComplexityService
{
    Task<ComplexityAnalysisResult> AnalyzeComplexityAsync(string filePath, ComplexityOptions options);
    Task<MaintainabilityAnalysisResult> CalculateMaintainabilityAsync(string projectPath, MaintainabilityOptions options);
    Task<HotspotAnalysisResult> IdentifyHotspotsAsync(string path, HotspotOptions options);
}