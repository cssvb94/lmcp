using System.Text.RegularExpressions;

namespace LMCP.Client.CLI.Services;

public class SourceAnalyzer
{
    public List<ToolSourceInfo> AnalyzeDirectory(string path)
    {
        var tools = new List<ToolSourceInfo>();
        if (!Directory.Exists(path)) return tools;

        // Recursive search
        foreach (var file in Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories))
            tools.AddRange(AnalyzeFile(file));

        return tools;
    }

    private List<ToolSourceInfo> AnalyzeFile(string filePath)
    {
        var tools = new List<ToolSourceInfo>();
        var content = File.ReadAllText(filePath);
        var className = Path.GetFileNameWithoutExtension(filePath);

        // Improved Regex to find methods with [McpServerTool] attribute
        // Handles optional Description
        var methodMatches = Regex.Matches(content,
            @"\[McpServerTool(?:,\s*Description\s*=\s*""([^""]+)"")?\].*?\s+public\s+(?:async\s+)?Task<[^>]+>\s+(\w+)\s*\((.*?)\)",
            RegexOptions.Singleline);
        if (methodMatches.Count == 0)
            // Try non-async
            methodMatches = Regex.Matches(content,
                @"\[McpServerTool(?:,\s*Description\s*=\s*""([^""]+)"")?\].*?\s+public\s+\w+\s+(\w+)\s*\((.*?)\)",
                RegexOptions.Singleline);

        foreach (Match match in methodMatches)
        {
            var info = new ToolSourceInfo
            {
                ClassName = className,
                Description = match.Groups[1].Value,
                MethodName = match.Groups[2].Value
            };

            var paramsStr = match.Groups[3].Value;
            // Match [Description("...")] Type Name or just Type Name
            var paramMatches = Regex.Matches(paramsStr,
                @"(?:\[Description\s*=\s*""([^""]+)""\s*\]\s*)?(\w+(?:<[^>]+>)?)\s+(\w+)", RegexOptions.Singleline);

            foreach (Match pMatch in paramMatches)
            {
                var pType = pMatch.Groups[2].Value;
                var pName = pMatch.Groups[3].Value;

                if (pName == "logger" || pName == "cancellationToken") continue;

                info.Parameters.Add(new ParameterInfo
                {
                    Description = pMatch.Groups[1].Value,
                    Type = pType,
                    Name = pName
                });
            }

            tools.Add(info);
        }

        return tools;
    }
}