using System.ComponentModel;
using ModelContextProtocol.Server;

namespace LMCP.Server.Tools;

[McpServerToolType]
public class FileSearchTool
{
    [McpServerTool]
    [Description("Searches for files matching a pattern in a directory.")]
    public IEnumerable<string> search_files(
        [Description("The root directory to search in (absolute path)")]
        string path,
        [Description("The search pattern (e.g., *.cs, data_*.json)")]
        string pattern,
        [Description("Whether to search recursively")]
        bool recursive = true,
        ILogger<FileSearchTool>? logger = null)
    {
        logger?.LogInformation("🔍 search_files called for {Path} with pattern {Pattern}", path, pattern);

        if (!Directory.Exists(path))
        {
            logger?.LogWarning("❌ Directory not found: {Path}", path);
            throw new DirectoryNotFoundException($"Directory not found: {path}");
        }

        var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

        try
        {
            var files = Directory.EnumerateFiles(path, pattern, searchOption);
            // Materialize list to catch access exceptions early if possible, though strict enumeration is better for implementation details
            // For tool result, returning list is safer for serialization
            return files.ToList();
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "❌ Error during file search");
            throw;
        }
    }

    [McpServerTool]
    [Description("Searches for text content within files in a directory.")]
    public IEnumerable<GrepResult> grep_content(
        [Description("The root directory to search in (absolute path)")]
        string path,
        [Description("The text to search for")]
        string query,
        [Description("File pattern to include (e.g., *.cs)")]
        string pattern = "*",
        [Description("Whether to search recursively")]
        bool recursive = true,
        [Description("Case insensitive search")]
        bool caseInsensitive = false,
        ILogger<FileSearchTool>? logger = null)
    {
        logger?.LogInformation("🔍 grep_content called for {Path} searching '{Query}'", path, query);

        if (!Directory.Exists(path)) throw new DirectoryNotFoundException($"Directory not found: {path}");

        var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        var files = Directory.EnumerateFiles(path, pattern, searchOption);

        var results = new List<GrepResult>();
        var comparison = caseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        foreach (var file in files)
            try
            {
                var lines = File.ReadLines(file);
                var lineNumber = 1;
                foreach (var line in lines)
                {
                    if (line.Contains(query, comparison))
                        results.Add(new GrepResult
                        {
                            FilePath = file,
                            LineNumber = lineNumber,
                            Content = line.Trim()
                        });
                    lineNumber++;
                }
            }
            catch (Exception ex)
            {
                logger?.LogWarning(ex, "⚠️ Could not read file {File}", file);
                // Continue to next file
            }

        return results;
    }
}

public class GrepResult
{
    public string FilePath { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public string Content { get; set; } = string.Empty;
}