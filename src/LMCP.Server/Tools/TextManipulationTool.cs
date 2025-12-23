using System.ComponentModel;
using ModelContextProtocol.Server;

namespace LMCP.Server.Tools;

[McpServerToolType]
public class TextManipulationTool
{
    [McpServerTool]
    [Description("Replaces text in a file.")]
    public string replace_text(
        [Description("Absolute path to the file")]
        string path,
        [Description("Text to replace")] string oldText,
        [Description("Replacement text")] string newText,
        ILogger<TextManipulationTool>? logger = null)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"File not found: {path}");

        logger?.LogInformation("📝 Replacing text in {Path}", path);

        var content = File.ReadAllText(path);
        var newContent = content.Replace(oldText, newText);

        File.WriteAllText(path, newContent);

        return $"Replaced text in {path}";
    }

    [McpServerTool]
    [Description("Appends text to a file.")]
    public string append_text(
        [Description("Absolute path to the file")]
        string path,
        [Description("Content to append")] string content,
        ILogger<TextManipulationTool>? logger = null)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"File not found: {path}");

        logger?.LogInformation("📝 Appending text to {Path}", path);

        File.AppendAllText(path, content);

        return $"Appended text to {path}";
    }

    [McpServerTool]
    [Description("Prepends text to a file.")]
    public string prepend_text(
        [Description("Absolute path to the file")]
        string path,
        [Description("Content to prepend")] string content,
        ILogger<TextManipulationTool>? logger = null)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"File not found: {path}");

        logger?.LogInformation("📝 Prepending text to {Path}", path);

        var currentContent = File.ReadAllText(path);
        File.WriteAllText(path, content + currentContent);

        return $"Prepended text to {path}";
    }

    [McpServerTool]
    [Description("Inserts text at a specific line in a file.")]
    public string insert_text(
        [Description("Absolute path to the file")]
        string path,
        [Description("Line number (1-based) to insert before")]
        int line,
        [Description("Content to insert")] string content,
        ILogger<TextManipulationTool>? logger = null)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"File not found: {path}");

        if (line < 1) throw new ArgumentException("Line number must be 1 or greater");

        logger?.LogInformation("📝 Inserting text in {Path} at line {Line}", path, line);

        var lines = File.ReadAllLines(path).ToList();

        // If line is greater than file length, append
        if (line > lines.Count)
            lines.Add(content);
        else
            lines.Insert(line - 1, content);

        File.WriteAllLines(path, lines);

        return $"Inserted text in {path} at line {line}";
    }
}