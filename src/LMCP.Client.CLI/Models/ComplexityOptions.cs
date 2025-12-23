using Spectre.Console.Cli;
using System.ComponentModel;

namespace LMCP.Client.CLI.Models;

public class ComplexityCommandOptions : CommandSettings
{
    [CommandArgument(0, "<COMMAND>")]
    [Description("The complexity command: analyze, maintainability, hotspots")]
    public string Command { get; set; } = "analyze";

    [CommandArgument(1, "<PATH>")]
    [Description("Path to C# file, directory, or .csproj file")]
    public string TargetPath { get; set; } = string.Empty;

    [CommandOption("--threshold")]
    [Description("Complexity threshold for analysis (default: 10)")]
    public int Threshold { get; set; } = 10;

    [CommandOption("--min-index")]
    [Description("Minimum maintainability index (default: 60)")]
    public int MinIndex { get; set; } = 60;

    [CommandOption("--max-results")]
    [Description("Maximum results to return (default: 20)")]
    public int MaxResults { get; set; } = 20;

    [CommandOption("--format")]
    [Description("Output format: table, json (default: table)")]
    public OutputFormat Format { get; set; } = OutputFormat.Table;

    [CommandOption("--include-cognitive")]
    [Description("Include cognitive complexity in analysis (default: true)")]
    public bool IncludeCognitive { get; set; } = true;
}

public enum OutputFormat
{
    Table,
    Json
}