using Spectre.Console.Cli;
using System.ComponentModel;

namespace LMCP.Client.CLI.Models;

public class CodeStructureOptions : CommandSettings
{
    [CommandArgument(0, "<COMMAND>")]
    [Description("The structure command: list, extract")]
    public string Command { get; set; } = string.Empty;

    [CommandOption("--file <PATH>")]
    [Description("Absolute path to the C# file")]
    public string FilePath { get; set; } = string.Empty;

    [CommandOption("--class <NAME>")]
    [Description("Name of the class to extract (for extract command)")]
    public string? ClassName { get; set; }

    [CommandOption("--output <PATH>")]
    [Description("Output directory for extracted file (for extract command)")]
    public string? OutputPath { get; set; }
}