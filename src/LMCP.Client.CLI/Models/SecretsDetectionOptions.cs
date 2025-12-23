using Spectre.Console.Cli;
using System.ComponentModel;

namespace LMCP.Client.CLI.Models;

public class SecretsDetectionOptions : CommandSettings
{
    [CommandArgument(0, "<COMMAND>")]
    [Description("The secrets command: scan, analyze, report")]
    public string Command { get; set; } = "scan";

    [CommandArgument(1, "<PATH>")]
    [Description("Path to scan or target for the command")]
    public string TargetPath { get; set; } = ".";

    [CommandOption("--include-patterns")]
    [Description("File patterns to include (comma-separated, default: *.cs,*.js,*.ts,*.json,*.xml,*.config,*.env)")]
    public string? IncludePatterns { get; set; }

    [CommandOption("--exclude-patterns")]
    [Description("File patterns to exclude (comma-separated, default: */bin/*,*/obj/*,*/node_modules/*)")]
    public string? ExcludePatterns { get; set; }

    [CommandOption("--entropy-threshold")]
    [Description("Minimum entropy threshold for generic secret detection (default: 3.5)")]
    public double? EntropyThreshold { get; set; }

    [CommandOption("--format")]
    [Description("Output format: table, json (default: table)")]
    public OutputFormat Format { get; set; } = OutputFormat.Table;

    [CommandOption("--report-format")]
    [Description("Report format for generate_report command: json, sarif, text (default: json)")]
    public string? ReportFormat { get; set; }
}