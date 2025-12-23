using Spectre.Console.Cli;
using System.ComponentModel;

namespace LMCP.Client.CLI.Models;

public class FileSearchOptions : CommandSettings
{
    [CommandArgument(0, "<PATH>")]
    [Description("The root directory to search in (absolute path)")]
    public string Path { get; set; } = string.Empty;

    [CommandArgument(1, "<PATTERN>")]
    [Description("The search pattern (e.g., *.cs, data_*.json)")]
    public string Pattern { get; set; } = "*";

    [CommandOption("--recursive")]
    [Description("Whether to search recursively in subdirectories (default: true)")]
    public bool Recursive { get; set; } = true;
}