using System.ComponentModel;
using System.Text.RegularExpressions;
using ModelContextProtocol.Server;

namespace LMCP.Server.Tools;

[McpServerToolType]
public class SyntaxCheckerTool
{
    private static readonly Dictionary<string, (char open, char close)[]> LanguageBrackets = new()
    {
        { "js", new[] { ('{', '}'), ('[', ']'), ('(', ')') } },
        {
            "vue", new[] { ('{', '}'), ('[', ']'), ('(', ')'), ('<', '>') }
        }, // Includes tags as generic CheckBrackets logic might not suite tags, but basic brackets yes
        { "c", new[] { ('{', '}'), ('[', ']'), ('(', ')') } },
        { "cpp", new[] { ('{', '}'), ('[', ']'), ('(', ')') } },
        { "cs", new[] { ('{', '}'), ('[', ']'), ('(', ')') } },
        { "json", new[] { ('{', '}'), ('[', ']') } },
        { "html", new[] { ('<', '>') } }
    };

    private (bool lineComments, bool blockComments, bool singleQuotes, bool verbatim, bool htmlComments)
        GetLanguageFeatures(string language)
    {
        return language.ToLower() switch
        {
            "cs" => (true, true, false, true, false),
            "c" or "cpp" => (true, true, false, false, false),
            "js" or "vue" => (true, true, true, false, false),
            "json" => (false, false, false, false, false),
            "html" => (false, false, false, false, true),
            _ => (true, true, true, false, false) // Default
        };
    }

    [McpServerTool]
    [Description("Checks for balanced brackets in code content.")]
    public SyntaxCheckResult CheckBrackets(
        [Description("The content to check")] string content,
        [Description("Language ID (e.g., js, cs, json, cpp)")]
        string language,
        ILogger<SyntaxCheckerTool>? logger)
    {
        logger?.LogInformation("🔨 CheckBrackets tool called for language: {Language}", language);
        language = language.ToLowerInvariant();
        if (!LanguageBrackets.TryGetValue(language, out var brackets))
            // Default set if language not explicitly mapped
            brackets = new[] { ('{', '}'), ('[', ']'), ('(', ')') };

        var (supportsLineComments, supportsBlockComments, supportsSingleQuotes, supportsVerbatim, supportsHtmlComments
            ) = GetLanguageFeatures(language);

        var stack = new Stack<(char charValue, int line, int column)>();
        var lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

        var inString = false;
        var inSingleQuoteString = false;
        var inVerbatimString = false;
        var inLineComment = false;
        var inBlockComment = false;
        var inHtmlComment = false;

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            for (var j = 0; j < line.Length; j++)
            {
                var c = line[j];
                char? next = j + 1 < line.Length ? line[j + 1] : null;
                char? nextNext = j + 2 < line.Length ? line[j + 2] : null;

                // Handle HTML comments (<!-- -->)
                if (supportsHtmlComments && inHtmlComment)
                {
                    if (c == '-' && next == '-' && nextNext == '>')
                    {
                        inHtmlComment = false;
                        j += 2;
                    }

                    continue;
                }

                // Handle block comments (/* */)
                if (supportsBlockComments && inBlockComment)
                {
                    if (c == '*' && next == '/')
                    {
                        inBlockComment = false;
                        j++;
                    }

                    continue;
                }

                // Skip line comments
                if (supportsLineComments && inLineComment) continue;

                // Handle strings
                if (inString || inSingleQuoteString || inVerbatimString)
                {
                    if (inVerbatimString)
                    {
                        if (c == '"' && next == '"') j++; // Escaped quote in verbatim
                        else if (c == '"') inVerbatimString = false;
                    }
                    else if (inString)
                    {
                        if (c == '\\' && (next == '"' || next == '\\')) j++; // Escaped
                        else if (c == '"') inString = false;
                    }
                    else if (inSingleQuoteString)
                    {
                        if (c == '\\' && next == '\'') j++; // Escaped
                        else if (c == '\'') inSingleQuoteString = false;
                    }

                    continue;
                }

                // Detect start of contexts
                if (supportsHtmlComments && c == '<' && next == '!' && nextNext == '-')
                {
                    inHtmlComment = true;
                    j += 2;
                    continue;
                }

                if (supportsBlockComments && c == '/' && next == '*')
                {
                    inBlockComment = true;
                    j++;
                    continue;
                }

                if (supportsLineComments && c == '/' && next == '/')
                {
                    inLineComment = true;
                    j++;
                    continue;
                }

                if (supportsVerbatim && c == '@' && next == '"')
                {
                    inVerbatimString = true;
                    j++;
                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                    continue;
                }

                if (supportsSingleQuotes && c == '\'')
                {
                    inSingleQuoteString = true;
                    continue;
                }

                // Check brackets (only if not in excluded context)
                foreach (var (open, close) in brackets)
                {
                    if (c == open)
                    {
                        stack.Push((c, i + 1, j + 1));
                        break;
                    }

                    if (c == close)
                    {
                        if (stack.Count == 0 || stack.Peek().charValue != open)
                        {
                            // Found closing bracket but stack empty (unbalanced) or mismatch
                            if (stack.Count > 0 && GetMatchingOpen(stack.Peek().charValue, brackets) != c)
                                // Mismatch type
                                return new SyntaxCheckResult
                                {
                                    IsValid = false,
                                    Message =
                                        $"Mismatched bracket '{c}' at line {i + 1}, column {j + 1}. Expected closing pattern for '{stack.Peek().charValue}'."
                                };

                            return new SyntaxCheckResult
                            {
                                IsValid = false,
                                Message = $"Unexpected closing bracket '{c}' at line {i + 1}, column {j + 1}."
                            };
                        }

                        stack.Pop();
                        break;
                    }
                }
            }

            // Reset line-based flags
            inLineComment = false;
        }

        if (stack.Count > 0)
        {
            var (c, l, col) = stack.Pop();
            return new SyntaxCheckResult
            {
                IsValid = false,
                Message = $"Unclosed bracket '{c}' at line {l}, column {col}."
            };
        }

        return new SyntaxCheckResult { IsValid = true, Message = "Brackets are balanced." };
    }

    private char GetMatchingOpen(char open, (char open, char close)[] brackets)
    {
        foreach (var pair in brackets)
            if (pair.open == open)
                return pair.close;
        return ' ';
    }

    [McpServerTool]
    [Description("Checks for balanced HTML/XML tags.")]
    public SyntaxCheckResult CheckTags(
        [Description("The content to check")] string content,
        ILogger<SyntaxCheckerTool>? logger)
    {
        logger?.LogInformation("🔨 CheckTags tool called");
        // Simple regex based tag checker - advanced XML parsing is better but this is a lightweight tool
        // Ignores self-closing tags, comments, etc. broadly

        var stack = new Stack<(string tagName, int index)>();
        // Regex to find tags: <tagName> or </tagName>
        // Use a simple regex that captures <(/?)([\w-]+)...>
        // NOTE: This is naive and won't handle attributes with > inside strings perfectly, but good for basic checks
        var regex = new Regex(@"<\s*(/?)\s*([a-zA-Z0-9_-]+)[^>]*>", RegexOptions.Compiled);

        var matches = regex.Matches(content);

        var selfClosingTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "param", "source", "track",
            "wbr"
        };

        foreach (Match match in matches)
        {
            var fullTag = match.Value;
            var isClosing = match.Groups[1].Value == "/";
            var tagName = match.Groups[2].Value;

            // Check for self-closing in XML style <tag />
            if (fullTag.EndsWith("/>")) continue;

            // Check for HTML void elements
            if (selfClosingTags.Contains(tagName)) continue;

            if (!isClosing)
            {
                stack.Push((tagName, match.Index));
            }
            else
            {
                if (stack.Count == 0)
                    return new SyntaxCheckResult
                    {
                        IsValid = false,
                        Message = $"Unexpected closing tag </{tagName}> at index {match.Index}."
                    };

                var lastOpen = stack.Pop();
                if (!string.Equals(lastOpen.tagName, tagName, StringComparison.OrdinalIgnoreCase))
                    return new SyntaxCheckResult
                    {
                        IsValid = false,
                        Message =
                            $"Mismatched tag. Expected </{lastOpen.tagName}> but found </{tagName}> at index {match.Index}."
                    };
            }
        }

        if (stack.Count > 0)
        {
            var lastOpen = stack.Pop();
            return new SyntaxCheckResult
            {
                IsValid = false,
                Message = $"Unclosed tag <{lastOpen.tagName}> found at index {lastOpen.index}."
            };
        }

        return new SyntaxCheckResult { IsValid = true, Message = "Tags are balanced." };
    }
}

public class SyntaxCheckResult
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = string.Empty;
}