using LMCP.Server.Services;
using LMCP.Core.Models.Roslynator;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace LMCP.Server.Tools;

/// <summary>
/// MCP tools for .NET assembly security analysis
/// </summary>
[McpServerToolType]
public class AssemblySecurityTool
{
    private readonly IAssemblySecurityService _securityService;
    private readonly ILogger<AssemblySecurityTool> _logger;

    public AssemblySecurityTool(
        IAssemblySecurityService securityService,
        ILogger<AssemblySecurityTool> logger)
    {
        _securityService = securityService;
        _logger = logger;
    }

    /// <summary>
    /// Analyzes a .NET assembly for security vulnerabilities and issues
    /// </summary>
    [McpServerTool, Description("Analyze a .NET assembly for security vulnerabilities and issues")]
    public async Task<AssemblyAnalysisResult> analyze_assembly(
        [Description("Path to the .NET assembly (.dll or .exe) file")] string assemblyPath,
        ILogger<AssemblySecurityTool>? logger = null)
    {
        _logger.LogInformation("🔍 analyze_assembly tool called for target: {AssemblyPath}", assemblyPath);

        try
        {
            var result = await _securityService.AnalyzeAssemblyAsync(assemblyPath);
            _logger.LogInformation("✅ Assembly analysis completed: {Success}, {IssueCount} issues found",
                result.Success, result.SecurityIssues.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Assembly analysis failed");
            return new AssemblyAnalysisResult
            {
                Success = false,
                AssemblyPath = assemblyPath,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    /// <summary>
    /// Checks compiler hardening and security flags in an assembly
    /// </summary>
    [McpServerTool, Description("Check compiler hardening and security flags in a .NET assembly")]
    public async Task<HardeningStatus> check_hardening(
        [Description("Path to the .NET assembly (.dll or .exe) file")] string assemblyPath,
        ILogger<AssemblySecurityTool>? logger = null)
    {
        _logger.LogInformation("🛡️ check_hardening tool called for target: {AssemblyPath}", assemblyPath);

        try
        {
            var result = await _securityService.CheckHardeningAsync(assemblyPath);
            _logger.LogInformation("✅ Hardening check completed: {IsHardened}",
                result.IsHardened);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Hardening check failed");
            return new HardeningStatus
            {
                IsHardened = false,
                MissingHardening = new List<string> { "Analysis failed" }
            };
        }
    }

    /// <summary>
    /// Audits the assembly manifest for security attributes and configuration
    /// </summary>
    [McpServerTool, Description("Audit the assembly manifest for security attributes and configuration")]
    public async Task<ManifestAuditResult> audit_manifest(
        [Description("Path to the .NET assembly (.dll or .exe) file")] string assemblyPath,
        ILogger<AssemblySecurityTool>? logger = null)
    {
        _logger.LogInformation("📋 audit_manifest tool called for target: {AssemblyPath}", assemblyPath);

        try
        {
            var result = await _securityService.AuditManifestAsync(assemblyPath);
            _logger.LogInformation("✅ Manifest audit completed: {Success}, {IssueCount} issues found",
                result.Success, result.Issues.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Manifest audit failed");
            return new ManifestAuditResult
            {
                Success = false,
                Issues = new List<ManifestIssue> { new ManifestIssue { Type = "AuditFailure", Description = ex.Message } }
            };
        }
    }
}