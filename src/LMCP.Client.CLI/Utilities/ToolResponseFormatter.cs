using System.Text.Json;
using Spectre.Console;

namespace LMCP.Client.CLI.Utilities;

public static class ToolResponseFormatter
{
    public static void Format(dynamic result, string? toolName = null)
    {
        string json = JsonSerializer.Serialize(result.Content);
        try
        {
            var parsed = JsonSerializer.Deserialize<JsonElement>(json);
            if (parsed.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in parsed.EnumerateArray())
                    if (item.TryGetProperty("text", out var textProp))
                    {
                        var text = textProp.GetString() ?? "";
                        if (text.StartsWith("{") || text.StartsWith("["))
                            try
                            {
                                var innerParsed = JsonSerializer.Deserialize<JsonElement>(text);
                                DisplayFormattedJson(innerParsed, toolName);
                            }
                            catch (JsonException)
                            {
                                AnsiConsole.MarkupLine(
                                    "[yellow]Warning: Inner response appears to be JSON but could not be parsed.[/]");
                                AnsiConsole.WriteLine(text);
                            }
                        else
                            AnsiConsole.WriteLine(text);
                    }
            }
            else
            {
                AnsiConsole.WriteLine($"Unexpected response format: {json}");
            }
        }
        catch (JsonException)
        {
            AnsiConsole.WriteLine($"Raw response: {json}");
        }
    }

    private static void DisplayFormattedJson(JsonElement element, string? toolName)
    {
        if (toolName == "check_brackets" && element.TryGetProperty("isValid", out var isValidProp))
        {
            var isValid = isValidProp.GetBoolean();
            var color = isValid ? "green" : "red";
            var message = element.GetProperty("message").GetString() ?? "Unknown";
            AnsiConsole.MarkupLine(
                $"[{color}]{(isValid ? "✓" : "✗")} Brackets {(isValid ? "balanced" : "unbalanced")}[/]");
            if (!isValid) AnsiConsole.MarkupLine($"[{color}]Details: {message}[/]");
        }
        else if (toolName == "extract_class_to_file" && element.TryGetProperty("success", out var successProp))
        {
            var success = successProp.GetBoolean();
            var color = success ? "green" : "red";
            var message = element.TryGetProperty("message", out var msgProp) ? msgProp.GetString() :
                success ? "Extraction successful" : "Extraction failed";
            AnsiConsole.MarkupLine(
                $"[{color}]{(success ? "✓" : "✗")} Class extraction {(success ? "successful" : "failed")}[/]");
            if (!success || !string.IsNullOrEmpty(message)) AnsiConsole.MarkupLine($"[{color}]Details: {message}[/]");
        }
        else if (toolName == "add_memory" && element.TryGetProperty("success", out var addSuccessProp))
        {
            var success = addSuccessProp.GetBoolean();
            var color = success ? "green" : "red";
            var message = element.TryGetProperty("errorMessage", out var errorMsgProp) ? errorMsgProp.GetString() :
                success ? "Memo added successfully" : "Failed to add memo";
            var memoryId = element.TryGetProperty("memoryId", out var idProp) ? idProp.GetString() : null;
            AnsiConsole.MarkupLine($"[{color}]{(success ? "✓" : "✗")} Memo {(success ? "added" : "failed to add")}[/]");
            if (success && !string.IsNullOrEmpty(memoryId)) AnsiConsole.MarkupLine($"[{color}]ID: {memoryId}[/]");
            if (!success || !string.IsNullOrEmpty(message)) AnsiConsole.MarkupLine($"[{color}]Details: {message}[/]");
        }
        else if ((toolName == "search_memories" || toolName == "list_memories") &&
                 element.TryGetProperty("success", out var searchSuccessProp))
        {
            var success = searchSuccessProp.GetBoolean();
            var color = success ? "green" : "red";
            if (success)
            {
                var totalCount = element.TryGetProperty("totalCount", out var countProp) ? countProp.GetInt32() : 0;
                var results = element.TryGetProperty("results", out var resultsProp) ? resultsProp : default;

                AnsiConsole.MarkupLine($"[green]✓ Found {totalCount} memo{(totalCount != 1 ? "s" : "")}[/]");

                if (results.ValueKind == JsonValueKind.Array && results.GetArrayLength() > 0)
                {
                    var table = new Table();
                    table.AddColumn("ID");
                    table.AddColumn("Content");
                    table.AddColumn("Tags");
                    table.AddColumn("Importance");
                    table.AddColumn("Created");

                    foreach (var result in results.EnumerateArray())
                    {
                        var id = result.TryGetProperty("id", out var idProp) ? idProp.GetString() : "N/A";
                        var content = result.TryGetProperty("content", out var contentProp)
                            ? contentProp.GetString()
                            : "";
                        var tags = result.TryGetProperty("tags", out var tagsProp) &&
                                   tagsProp.ValueKind == JsonValueKind.Array
                            ? string.Join(", ",
                                tagsProp.EnumerateArray().Select(t => t.GetString())
                                    .Where(s => !string.IsNullOrEmpty(s)))
                            : "";
                        var importance = result.TryGetProperty("importance", out var impProp) ? impProp.GetInt32() : 0;
                        var created = result.TryGetProperty("createdAt", out var createdProp)
                            ? createdProp.GetString()
                            : "";

                        // Truncate content for display
                        var truncatedContent = content?.Length > 50 ? content.Substring(0, 47) + "..." : content;

                        table.AddRow(
                            id?.Substring(0, 8) ?? "N/A",
                            truncatedContent ?? "",
                            tags,
                            importance.ToString(),
                            created ?? ""
                        );
                    }

                    AnsiConsole.Write(table);
                }
            }
            else
            {
                var message = element.TryGetProperty("errorMessage", out var errorMsgProp)
                    ? errorMsgProp.GetString()
                    : "Search failed";
                AnsiConsole.MarkupLine($"[{color}]✗ {message}[/]");
            }
        }
        else if (toolName == "inspectcode" && element.TryGetProperty("success", out var inspectSuccessProp))
        {
            var success = inspectSuccessProp.GetBoolean();
            var color = success ? "green" : "red";
            if (success)
            {
                var issues = element.TryGetProperty("issues", out var issuesProp) &&
                             issuesProp.ValueKind == JsonValueKind.Array
                    ? issuesProp
                    : default;
                var issueCount = issues.GetArrayLength();

                AnsiConsole.MarkupLine($"[green]✓ InspectCode completed - Found {issueCount} issues[/]");

                if (issueCount > 0)
                {
                    // Show top 10 issues with severity-based colors
                    const int maxDisplay = 10;
                    var displayedCount = Math.Min(maxDisplay, issueCount);

                    var table = new Table();
                    table.AddColumn("File");
                    table.AddColumn("Line");
                    table.AddColumn("Type");
                    table.AddColumn("Severity");
                    table.AddColumn("Message");

                    for (var i = 0; i < displayedCount; i++)
                    {
                        var issue = issues[i];
                        var file = issue.TryGetProperty("file", out var fileProp)
                            ? fileProp.GetString() ?? "Unknown"
                            : "Unknown";
                        var line = issue.TryGetProperty("line", out var lineProp) ? lineProp.GetInt32() : 0;
                        var typeId = issue.TryGetProperty("typeId", out var typeProp)
                            ? typeProp.GetString() ?? "Unknown"
                            : "Unknown";
                        var severity = issue.TryGetProperty("severity", out var sevProp)
                            ? sevProp.GetString() ?? "UNKNOWN"
                            : "UNKNOWN";
                        var message = issue.TryGetProperty("message", out var msgProp) ? msgProp.GetString() ?? "" : "";

                        var severityColor = severity.ToUpper() switch
                        {
                            "ERROR" => "red",
                            "WARNING" => "yellow",
                            "SUGGESTION" => "blue",
                            "HINT" => "cyan",
                            _ => "white"
                        };

                        // Truncate message for display
                        var truncatedMessage = message.Length > 50 ? message.Substring(0, 47) + "..." : message;

                        table.AddRow(
                            Path.GetFileName(file),
                            line.ToString(),
                            typeId,
                            $"[{severityColor}]{severity}[/]",
                            truncatedMessage
                        );
                    }

                    AnsiConsole.Write(table);

                    // Show summary of remaining issues
                    if (issueCount > maxDisplay)
                    {
                        var remaining = issues.EnumerateArray().Skip(maxDisplay);
                        var severityGroups = remaining
                            .GroupBy(i =>
                                i.TryGetProperty("severity", out var s) ? s.GetString() ?? "UNKNOWN" : "UNKNOWN")
                            .ToDictionary(g => g.Key, g => g.Count());

                        AnsiConsole.MarkupLine($"\n[yellow]... and {issueCount - maxDisplay} more issues:[/]");

                        foreach (var group in severityGroups.OrderBy(g => g.Key))
                        {
                            var sevColor = group.Key.ToUpper() switch
                            {
                                "ERROR" => "red",
                                "WARNING" => "yellow",
                                "SUGGESTION" => "blue",
                                "HINT" => "cyan",
                                _ => "white"
                            };
                            AnsiConsole.MarkupLine($"  [{sevColor}]• {group.Value} {group.Key.ToLower()} issues[/]");
                        }
                    }
                }
            }
            else
            {
                var message = element.TryGetProperty("errorMessage", out var errorMsgProp)
                    ? errorMsgProp.GetString()
                    : "InspectCode failed";
                AnsiConsole.MarkupLine($"[{color}]✗ {message}[/]");
            }
        }
        else if (toolName == "cleanupcode" && element.TryGetProperty("success", out var cleanupSuccessProp))
        {
            var success = cleanupSuccessProp.GetBoolean();
            var color = success ? "green" : "red";
            if (success)
            {
                var modifiedFiles = element.TryGetProperty("modifiedFiles", out var filesProp) &&
                                    filesProp.ValueKind == JsonValueKind.Array
                    ? filesProp
                    : default;
                var fileCount = modifiedFiles.GetArrayLength();
                var executionTime = element.TryGetProperty("executionTime", out var timeProp)
                    ? TimeSpan.Parse(timeProp.GetString() ?? "00:00:00")
                    : TimeSpan.Zero;

                AnsiConsole.MarkupLine($"[green]✓ CleanupCode completed - Modified {fileCount} files[/]");

                if (fileCount > 0)
                {
                    AnsiConsole.MarkupLine("\n[green]Modified files:[/]");

                    var tree = new Tree("[green]📁 Modified Files[/]");
                    foreach (var file in modifiedFiles.EnumerateArray())
                    {
                        var filePath = file.GetString();
                        if (!string.IsNullOrEmpty(filePath))
                            // Show full paths as requested
                            tree.AddNode($"[blue]{filePath}[/]");
                    }

                    AnsiConsole.Write(tree);
                }

                AnsiConsole.MarkupLine($"\n[dim]Execution time: {executionTime.TotalSeconds:F1}s[/]");
            }
            else
            {
                var message = element.TryGetProperty("errorMessage", out var errorMsgProp)
                    ? errorMsgProp.GetString()
                    : "CleanupCode failed";
                AnsiConsole.MarkupLine($"[{color}]✗ {message}[/]");
            }
        }
        else
        {
            // Default: Pretty-print JSON
            PrettyPrintJson(element);
        }
    }

    private static void PrettyPrintJson(JsonElement element)
    {
        AnsiConsole.WriteLine(JsonSerializer.Serialize(element, new JsonSerializerOptions { WriteIndented = true }));
    }
}