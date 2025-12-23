namespace LMCP.Server.Configuration;

/// <summary>
///     Configuration settings for JetBrains ReSharper CLI integration
/// </summary>
public class JetBrainsSettings
{
    public string InspectCodePath { get; set; } = "dotnet jb inspectcode";
    public string CleanupCodePath { get; set; } = "dotnet jb cleanupcode";
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(10);
    public List<string> AllowedPaths { get; set; } = new() { "/src", "/workspace", "." };
    public string LogLevel { get; set; } = "Information";
    public int MaxConcurrency { get; set; } = 2;
    public bool EnableProgressReporting { get; set; } = true;
    public string DefaultSolution { get; set; } = "lmcp.sln";
}