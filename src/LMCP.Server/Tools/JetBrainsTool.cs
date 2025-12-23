using System.ComponentModel;
using System.Text.Json;
using LMCP.Core.Models.JetBrains;
using LMCP.Server.Services.JetBrains;
using ModelContextProtocol.Server;

namespace LMCP.Server.Tools;

/// <summary>
///     MCP tools for JetBrains ReSharper CLI
/// </summary>
[McpServerToolType]
public class JetBrainsTool
{
    private readonly IJetBrainsCliService _cliService;
    private readonly ILogger<JetBrainsTool> _logger;

    public JetBrainsTool(
        IJetBrainsCliService cliService,
        ILogger<JetBrainsTool> logger)
    {
        _cliService = cliService;
        _logger = logger;
    }

    /// <summary>
    ///     Runs ReSharper InspectCode to find issues in a solution or project
    /// </summary>
    [McpServerTool]
    [Description("Runs ReSharper InspectCode to find issues in a solution or project")]
    public async Task<InspectCodeResult> InspectCodeAsync(
        [Description("Path to solution or project file")]
        string targetPath,
        [Description("Specific inspection profile to use")]
        string? profile = null,
        [Description("Additional options as JSON string")]
        string? optionsJson = null)
    {
        _logger.LogInformation("🔨 InspectCode tool called for target: {TargetPath}", targetPath);

        try
        {
            var options = ParseOptionsJson(optionsJson);
            var result = await _cliService.InspectAsync(targetPath, profile, options);

            _logger.LogInformation("✅ InspectCode completed: {Success}, {IssueCount} issues",
                result.Success, result.Issues.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ InspectCode failed");
            return new InspectCodeResult
            {
                Success = false,
                ErrorMessage = ex.Message,
                TargetPath = targetPath
            };
        }
    }

    /// <summary>
    ///     Runs ReSharper CleanupCode to automatically fix formatting and style issues
    /// </summary>
    [McpServerTool]
    [Description("Runs ReSharper CleanupCode to automatically fix formatting and style issues")]
    public async Task<CleanupCodeResult> CleanupCodeAsync(
        [Description("Path to solution or project file")]
        string targetPath,
        [Description("Specific cleanup profile to use")]
        string? profile = null,
        [Description("Additional options as JSON string")]
        string? optionsJson = null)
    {
        _logger.LogInformation("🧹 CleanupCode tool called for target: {TargetPath}", targetPath);

        try
        {
            var options = ParseOptionsJson(optionsJson);
            var result = await _cliService.CleanupAsync(targetPath, profile, options);

            _logger.LogInformation("✅ CleanupCode completed: {Success}", result.Success);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ CleanupCode failed");
            return new CleanupCodeResult
            {
                Success = false,
                ErrorMessage = ex.Message,
                TargetPath = targetPath
            };
        }
    }

    private Dictionary<string, string>? ParseOptionsJson(string? optionsJson)
    {
        if (string.IsNullOrEmpty(optionsJson)) return null;
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(optionsJson);
        }
        catch
        {
            _logger.LogWarning("Failed to parse options JSON: {OptionsJson}", optionsJson);
            return null;
        }
    }
}