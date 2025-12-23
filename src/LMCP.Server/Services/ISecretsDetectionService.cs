using LMCP.Core.Models.Roslynator;

namespace LMCP.Server.Services;

/// <summary>
/// Service for detecting secrets and sensitive information in codebases
/// </summary>
public interface ISecretsDetectionService
{
    Task<SecretsScanResult> ScanSecretsAsync(ScanSecretsOptions options);
    Task<PatternsAnalysisResult> AnalyzePatternsAsync(AnalyzePatternsOptions options);
    Task<SecretsReportResult> GenerateReportAsync(GenerateReportOptions options);
}