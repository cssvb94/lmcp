using LMCP.Client.CLI.Models;
using LMCP.Client.CLI.Services;
using Spectre.Console;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Commands;

/// <summary>
///     Command for managing test data files used by CLI tools
/// </summary>
public class TestDataCommand : AsyncCommand<TestDataOptions>
{
    public override async Task<int> ExecuteAsync(CommandContext context, TestDataOptions settings)
    {
        return settings.Action switch
        {
            "list" => await ExecuteListAsync(settings),
            "validate" => await ExecuteValidateAsync(settings),
            "generate" => await ExecuteGenerateAsync(settings),
            "info" => await ExecuteInfoAsync(settings),
            "path" => await ExecutePathAsync(settings),
            "create" => await ExecuteCreateAsync(settings),
            _ => throw new ArgumentException($"Unknown action: {settings.Action}")
        };
    }

    private async Task<int> ExecuteListAsync(TestDataOptions settings)
    {
        var testFiles = TestDataManager.GetAllTestFiles();

        if (!testFiles.Any())
        {
            AnsiConsole.MarkupLine("[red]No test files found in search paths.[/]");
            return 1;
        }

        var table = new Table();
        table.AddColumn("Category");
        table.AddColumn("File");
        table.AddColumn("Size");
        table.AddColumn("Modified");
        table.AddColumn("Description");

        foreach (var category in testFiles.OrderBy(c => c.Key))
            foreach (var file in category.Value.OrderBy(f => f.Name))
                table.AddRow(
                    category.Key,
                    file.Name,
                    FormatFileSize(file.Size),
                    file.LastModified.ToString("yyyy-MM-dd HH:mm"),
                    file.Description
                );

        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine(
            $"[green]Found {testFiles.Sum(c => c.Value.Count)} test files in {testFiles.Count} categories.[/]");

        return 0;
    }

    private async Task<int> ExecuteValidateAsync(TestDataOptions settings)
    {
        var validationResults = TestDataManager.ValidateTestFiles();

        if (!validationResults.Any())
        {
            AnsiConsole.MarkupLine("[yellow]No test files found to validate.[/]");
            return 1;
        }

        var table = new Table();
        table.AddColumn("File");
        table.AddColumn("Status");
        table.AddColumn("Details");

        var validCount = 0;
        var invalidCount = 0;

        foreach (var result in validationResults.OrderBy(r => r.Key))
        {
            var status = result.Value.IsValid ? "[green]✓ Valid[/]" : "[red]✗ Invalid[/]";
            var details = result.Value.IsValid ? "OK" : result.Value.ErrorMessage ?? "Unknown error";

            if (result.Value.IsValid) validCount++;
            else invalidCount++;

            table.AddRow(result.Key, status, details);
        }

        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine(
            $"[green]Valid: {validCount}[/] | [red]Invalid: {invalidCount}[/] | Total: {validationResults.Count}");

        return invalidCount > 0 ? 1 : 0;
    }

    private async Task<int> ExecuteGenerateAsync(TestDataOptions settings)
    {
        var generated = TestDataManager.GenerateMissingTestFiles();

        if (!generated.Any())
        {
            AnsiConsole.MarkupLine("[green]All test files already exist.[/]");
            return 0;
        }

        AnsiConsole.MarkupLine("[green]Generated missing test files:[/]");

        foreach (var file in generated) AnsiConsole.MarkupLine($"  [blue]{file}[/]");

        AnsiConsole.MarkupLine($"[green]Successfully generated {generated.Count} test files.[/]");

        return 0;
    }

    private async Task<int> ExecuteInfoAsync(TestDataOptions settings)
    {
        if (string.IsNullOrEmpty(settings.Target))
        {
            AnsiConsole.MarkupLine("[red]Please specify a file path (category/filename).[/]");
            return 1;
        }

        var parts = settings.Target.Split('/', 2);
        if (parts.Length != 2)
        {
            AnsiConsole.MarkupLine("[red]Invalid file path format. Use: category/filename[/]");
            return 1;
        }

        var fileInfo = TestDataManager.GetTestFileInfo(parts[0], parts[1]);

        if (fileInfo == null)
        {
            AnsiConsole.MarkupLine($"[red]Test file '{settings.Target}' not found.[/]");
            return 1;
        }

        var table = new Table();
        table.AddColumn("Property");
        table.AddColumn("Value");

        table.AddRow("Name", fileInfo.Name);
        table.AddRow("Path", fileInfo.Path);
        table.AddRow("Size", FormatFileSize(fileInfo.Size));
        table.AddRow("Modified", fileInfo.LastModified.ToString("yyyy-MM-dd HH:mm:ss"));
        table.AddRow("Description", fileInfo.Description);

        AnsiConsole.Write(table);

        // Try to show a preview of the content
        try
        {
            var content = await File.ReadAllTextAsync(fileInfo.Path);
            var lines = content.Split('\n');
            var preview = string.Join('\n', lines.Take(Math.Min(10, lines.Length)));

            AnsiConsole.MarkupLine("\n[blue]Content Preview (first 10 lines):[/]");
            AnsiConsole.WriteLine(preview);

            if (lines.Length > 10) AnsiConsole.MarkupLine($"[dim]... and {lines.Length - 10} more lines[/]");
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[yellow]Could not read file content: {ex.Message}[/]");
        }

        return 0;
    }

    private async Task<int> ExecutePathAsync(TestDataOptions settings)
    {
        var paths = TestDataManager.GetSearchPaths();

        AnsiConsole.MarkupLine("[blue]Test data search paths (in order):[/]");

        foreach (var path in paths)
        {
            var exists = Directory.Exists(path);
            var status = exists ? "[green]✓[/]" : "[red]✗[/]";
            AnsiConsole.MarkupLine($"  {status} {path}");
        }

        return 0;
    }

    private async Task<int> ExecuteCreateAsync(TestDataOptions settings)
    {
        if (string.IsNullOrEmpty(settings.Target))
        {
            AnsiConsole.MarkupLine("[red]Please specify a file path (category/filename).[/]");
            return 1;
        }

        var parts = settings.Target.Split('/', 2);
        if (parts.Length != 2)
        {
            AnsiConsole.MarkupLine("[red]Invalid file path format. Use: category/filename[/]");
            return 1;
        }

        var category = parts[0];
        var filename = parts[1];

        // Find the first writable path
        var searchPaths = TestDataManager.GetSearchPaths();
        string? targetPath = null;

        foreach (var basePath in searchPaths)
            try
            {
                var categoryPath = Path.Combine(basePath, category);
                Directory.CreateDirectory(categoryPath);

                var filePath = Path.Combine(categoryPath, filename);
                if (!File.Exists(filePath))
                {
                    targetPath = filePath;
                    break;
                }
            }
            catch
            {
            }

        if (targetPath == null)
        {
            AnsiConsole.MarkupLine("[red]Could not find a writable location for test files.[/]");
            return 1;
        }

        // Get template content
        var template = GetTemplateContent(category, filename);

        try
        {
            await File.WriteAllTextAsync(targetPath, template);
            AnsiConsole.MarkupLine($"[green]Created test file: {settings.Target}[/]");
            AnsiConsole.MarkupLine($"[blue]Path: {targetPath}[/]");
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Failed to create file: {ex.Message}[/]");
            return 1;
        }

        return 0;
    }

    private static string FormatFileSize(long bytes)
    {
        const long KB = 1024;
        const long MB = KB * 1024;

        return bytes switch
        {
            < KB => $"{bytes} B",
            < MB => $"{bytes / (double)KB:F1} KB",
            _ => $"{bytes / (double)MB:F1} MB"
        };
    }

    private static string GetTemplateContent(string category, string filename)
    {
        return (category, filename) switch
        {
            ("brackets", _) => @"// Bracket testing template
public class Test {
    public void Method() {
        if (true) { }  // Balanced
    }
}",
            ("text", _) when filename.EndsWith(".txt") => "Sample text for analysis and testing.",
            ("text", _) when filename.EndsWith(".cs") => @"using System;
class Test { }",
            ("text", _) when filename.EndsWith(".html") => "<html><body><p>Test</p></body></html>",
            ("manipulation", _) => "Content for manipulation testing.",
            ("embedding", _) when filename.EndsWith(".txt") => "Text for embedding testing.",
            ("embedding", _) when filename.EndsWith(".json") => @"{
  ""testCases"": [
    { ""text1"": ""test"", ""text2"": ""test"" }
  ]
}",
            ("memory", _) => "Content for memory system testing.",
            ("di", _) => @"using Microsoft.Extensions.DependencyInjection;
// DI test code",
            _ => "// Template content\n// Add your test content here"
        };
    }
}