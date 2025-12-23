using Spectre.Console.Cli;
using System.ComponentModel;

namespace LMCP.Client.CLI.Models;

public class PerformanceProfilingOptions : CommandSettings
{
    [CommandArgument(0, "<COMMAND>")]
    [Description("The performance command: profile, hotspots, report")]
    public string Command { get; set; } = "profile";

    [CommandArgument(1, "<PATH>")]
    [Description("Path to analyze or target for the command")]
    public string TargetPath { get; set; } = ".";

    [CommandOption("--include-patterns")]
    [Description("File patterns to include (comma-separated, default: *.cs)")]
    public string? IncludePatterns { get; set; }

    [CommandOption("--exclude-patterns")]
    [Description("File patterns to exclude (comma-separated, default: */bin/*,*/obj/*,*/Test*)")]
    public string? ExcludePatterns { get; set; }

    [CommandOption("--rules")]
    [Description("Performance rules to check (comma-separated, default: all)")]
    public string? Rules { get; set; }

    [CommandOption("--format")]
    [Description("Output format: table, json (default: table)")]
    public OutputFormat Format { get; set; } = OutputFormat.Table;

    [CommandOption("--report-format")]
    [Description("Report format for generate_report command: json, html, text (default: json)")]
    public string? ReportFormat { get; set; }

    [CommandOption("--top-count")]
    [Description("Number of top hotspots to show (default: 10)")]
    public int? TopCount { get; set; }
}