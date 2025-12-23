namespace LMCP.Server.Configuration;

/// <summary>
///     Configuration settings for Roslynator integration
/// </summary>
public class RoslynatorSettings
{
    public string ToolPath { get; set; } = "dotnet roslynator";
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(5);
    public long MaxFileSize { get; } = 10 * 1024 * 1024; // 10MB
    public bool CacheEnabled { get; } = true;
    public TimeSpan CacheDuration { get; } = TimeSpan.FromHours(1);
    public List<string> AllowedPaths { get; } = new() { "/src", "/workspace", "." };
    public List<string> DefaultAnalyzers { get; set; } = new() { "Roslynator.Analyzers" };
    public string OutputFormat { get; set; } = "xml";
    public string LogLevel { get; set; } = "Information";
    public int MaxConcurrency { get; set; } = 4;
    public bool EnableProgressReporting { get; set; } = true;
}