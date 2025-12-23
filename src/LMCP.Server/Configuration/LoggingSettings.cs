namespace LMCP.Server.Configuration;

/// <summary>
///     Logging settings configuration
/// </summary>
public class LoggingSettings
{
    public string LogLevel { get; set; } = "Information";
    public bool EnableRequestLogging { get; set; } = true;
}