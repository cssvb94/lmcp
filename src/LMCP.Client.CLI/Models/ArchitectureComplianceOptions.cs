using Spectre.Console.Cli;
using System.ComponentModel;

namespace LMCP.Client.CLI.Models;

public class ArchitectureComplianceCliOptions : CommandSettings
{
    [CommandArgument(0, "<COMMAND>")]
    [Description("The architecture command: check, analyze, report")]
    public string Command { get; set; } = "check";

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
    [Description("Architecture rules to check (comma-separated, default: all)")]
    public string? Rules { get; set; }

    [CommandOption("--format")]
    [Description("Output format: table, json (default: table)")]
    public OutputFormat Format { get; set; } = OutputFormat.Table;

    [CommandOption("--report-format")]
    [Description("Report format for generate_architecture_report command: json, html, text, sarif (default: json)")]
    public string? ReportFormat { get; set; }

    [CommandOption("--generate-graph")]
    [Description("Generate dependency graph in analyze command (default: false)")]
    public bool? GenerateGraph { get; set; }
}