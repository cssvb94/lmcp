using Spectre.Console.Cli;
using System.ComponentModel;

namespace LMCP.Client.CLI.Models;

public class NuGetSecurityOptions : CommandSettings
{
    [CommandArgument(0, "<COMMAND>")]
    [Description("The security command: scan, licenses, audit")]
    public string Command { get; set; } = "scan";

    [CommandArgument(1, "<PATH>")]
    [Description("Path to .csproj file or directory")]
    public string TargetPath { get; set; } = string.Empty;

    [CommandOption("--format")]
    [Description("Output format: table, json (default: table)")]
    public OutputFormat Format { get; set; } = OutputFormat.Table;
}