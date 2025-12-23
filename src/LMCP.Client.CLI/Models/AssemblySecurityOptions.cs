using Spectre.Console.Cli;
using System.ComponentModel;

namespace LMCP.Client.CLI.Models;

public class AssemblySecurityOptions : CommandSettings
{
    [CommandArgument(0, "<COMMAND>")]
    [Description("The security command: analyze, hardening, manifest")]
    public string Command { get; set; } = "analyze";

    [CommandArgument(1, "<PATH>")]
    [Description("Path to the .NET assembly (.dll or .exe) file")]
    public string AssemblyPath { get; set; } = string.Empty;

    [CommandOption("--format")]
    [Description("Output format: table, json (default: table)")]
    public OutputFormat Format { get; set; } = OutputFormat.Table;
}