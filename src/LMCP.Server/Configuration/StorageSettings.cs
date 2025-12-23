namespace LMCP.Server.Configuration;

/// <summary>
///     Settings for memory storage
/// </summary>
public class StorageSettings
{
    /// <summary>
    ///     Directory name for storing memo files (relative to project)
    /// </summary>
    public string MemosDirectory { get; } = "memos";

    /// <summary>
    ///     Index file name for tracking all memories
    /// </summary>
    public string IndexFile { get; } = "index.json";

    /// <summary>
    ///     Auto-save interval for the memory index
    /// </summary>
    public TimeSpan AutoSaveInterval { get; set; } = TimeSpan.FromMinutes(5);
}