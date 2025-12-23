using LMCP.Server.Services;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace LMCP.Server.Tools;

/// <summary>
/// MCP tools for NuGet security analysis
/// </summary>
[McpServerToolType]
public class NuGetSecurityTool
{
    private readonly INuGetSecurityService _securityService;
    private readonly ILogger<NuGetSecurityTool> _logger;

    public NuGetSecurityTool(
        INuGetSecurityService securityService,
        ILogger<NuGetSecurityTool> logger)
    {
        _securityService = securityService;
        _logger = logger;
    }

    /// <summary>
    /// Scans NuGet dependencies for vulnerabilities
    /// </summary>
    [McpServerTool, Description("Scan NuGet dependencies for security vulnerabilities")]
    public async Task<NuGetSecurityScanResult> scan_dependencies(
        [Description("Path to .csproj file or directory")] string targetPath,
        ILogger<NuGetSecurityTool>? logger = null)
    {
        _logger.LogInformation("🔍 scan_dependencies tool called for target: {TargetPath}", targetPath);

        try
        {
            var result = await _securityService.ScanDependenciesAsync(targetPath);
            _logger.LogInformation("✅ Dependency scan completed: {Success}, {PackageCount} packages analyzed",
                result.Success, result.TotalPackages);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Dependency scan failed");
            return new NuGetSecurityScanResult
            {
                Success = false,
                TargetPath = targetPath,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Checks package licenses for compatibility
    /// </summary>
    [McpServerTool, Description("Check NuGet package licenses for compatibility")]
    public async Task<LicenseAuditResult> check_licenses(
        [Description("Path to .csproj file or directory")] string targetPath,
        ILogger<NuGetSecurityTool>? logger = null)
    {
        _logger.LogInformation("📋 check_licenses tool called for target: {TargetPath}", targetPath);

        try
        {
            var result = await _securityService.CheckLicensesAsync(targetPath);
            _logger.LogInformation("✅ License check completed: {Success}, {CompatibleCount}/{TotalCount} compatible",
                result.Success, result.Licenses.Count(l => l.IsCompatible), result.Licenses.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ License check failed");
            return new LicenseAuditResult
            {
                Success = false,
                TargetPath = targetPath,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Performs comprehensive security audit of dependencies
    /// </summary>
    [McpServerTool, Description("Perform comprehensive security audit of NuGet dependencies")]
    public async Task<SecurityAuditResult> audit_dependencies(
        [Description("Path to .csproj file or directory")] string targetPath,
        ILogger<NuGetSecurityTool>? logger = null)
    {
        _logger.LogInformation("🛡️ audit_dependencies tool called for target: {TargetPath}", targetPath);

        try
        {
            var result = await _securityService.AuditDependenciesAsync(targetPath);
            _logger.LogInformation("✅ Security audit completed: {Success}, score: {Score}/100 ({Grade})",
                result.Success, result.SecurityScore.OverallScore, result.SecurityScore.Grade);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Security audit failed");
            return new SecurityAuditResult
            {
                Success = false,
                TargetPath = targetPath,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }
}