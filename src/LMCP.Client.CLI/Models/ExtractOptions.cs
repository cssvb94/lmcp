using System.ComponentModel;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Models;

public class ExtractOptions : CommandSettings
{
    [CommandOption("--source <PATH>")]
    [Description("Absolute path to the source C# file")]
    public string SourcePath { get; set; } = string.Empty;

    [CommandOption("--class <NAME>")]
    [Description("Name of the class to extract")]
    public string ClassName { get; set; } = string.Empty;

    [CommandOption("--dest <DIR>")]
    [Description("Directory to save the extracted file")]
    public string DestinationDir { get; set; } = string.Empty;

    [CommandOption("--remove")]
    [Description("Remove the class from the original file (default: false for testing)")]
    public bool RemoveFromOriginal { get; set; }

    [CommandOption("--test <TOOL>")]
    [Description("Tool to test on the source file content (e.g., check_brackets)")]
    public string? TestTool { get; set; }

    [CommandOption("--test-embedding")]
    [Description("Test the embedding service via MCP server")]
    public bool TestEmbedding { get; set; }

    [CommandOption("--test-jetbrains")]
    [Description("Test JetBrains ReSharper tools")]
    public bool TestJetBrains { get; set; }

    [CommandOption("--test-text-analysis")]
    [Description("Test text analysis tools on a file")]
    public bool TestTextAnalysis { get; set; }

    [CommandOption("--jetbrains-tool")]
    [Description("Tool to test: inspectcode, cleanupcode, or both (default: both)")]
    public string JetBrainsTool { get; set; } = "both";

    [CommandOption("--jetbrains-target")]
    [Description("Target path (defaults to auto-detected solution/project)")]
    public string? JetBrainsTarget { get; set; }
}