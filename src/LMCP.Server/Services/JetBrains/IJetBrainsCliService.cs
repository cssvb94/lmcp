using LMCP.Core.Models.JetBrains;

namespace LMCP.Server.Services.JetBrains;

/// <summary>
///     Interface for executing JetBrains ReSharper CLI commands
/// </summary>
public interface IJetBrainsCliService
{
    /// <summary>
    ///     Runs InspectCode on a solution or project
    /// </summary>
    Task<InspectCodeResult> InspectAsync(string targetPath, string? profile = null,
        Dictionary<string, string>? additionalOptions = null);

    /// <summary>
    ///     Runs CleanupCode on a solution or project
    /// </summary>
    Task<CleanupCodeResult> CleanupAsync(string targetPath, string? profile = null,
        Dictionary<string, string>? additionalOptions = null);
}