using System.ComponentModel;
using System.Text.RegularExpressions;
using ModelContextProtocol.Server;

namespace LMCP.Server.Tools;

[McpServerToolType]
public class TextAnalysisTool
{
    [McpServerTool]
    [Description("Counts the number of words in a text.")]
    public int count_words(
        [Description("The text to analyze")] string text,
        ILogger<TextAnalysisTool>? logger)
    {
        logger?.LogInformation("🔨 count_words tool called");
        if (string.IsNullOrWhiteSpace(text)) return 0;

        // Simple word count using regex to handle whitespace
        return Regex.Matches(text, @"[\w-]+").Count;
    }

    [McpServerTool]
    [Description("Counts the number of lines in a text.")]
    public int count_lines(
        [Description("The text to analyze")] string text,
        ILogger<TextAnalysisTool>? logger)
    {
        logger?.LogInformation("🔨 count_lines tool called");
        if (string.IsNullOrEmpty(text)) return 0;

        // Count newlines + 1 if not empty
        // Handle different line endings
        var lines = text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        // If the text ends with a newline, Split returns an empty string at the end. 
        // Usually line count refers to actual content lines or total physical lines. 
        // For simplicity, array length is a good proxy.
        return lines.Length;
    }

    [McpServerTool]
    [Description("Returns detailed statistics about the text.")]
    public TextStats get_text_stats(
        [Description("The text to analyze")] string text,
        ILogger<TextAnalysisTool>? logger)
    {
        logger?.LogInformation("🔨 get_text_stats tool called");
        if (string.IsNullOrEmpty(text)) return new TextStats();

        return new TextStats
        {
            CharacterCount = text.Length,
            WordCount = count_words(text, logger),
            LineCount = count_lines(text, logger),
            NonWhitespaceCharacterCount = text.Count(c => !char.IsWhiteSpace(c))
        };
    }
}

public class TextStats
{
    public int CharacterCount { get; set; }
    public int WordCount { get; set; }
    public int LineCount { get; set; }
    public int NonWhitespaceCharacterCount { get; set; }
}