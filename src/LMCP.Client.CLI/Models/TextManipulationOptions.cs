using Spectre.Console.Cli;
using System.ComponentModel;

namespace LMCP.Client.CLI.Models;

public class TextManipulationOptions : CommandSettings
{
    [CommandArgument(0, "<COMMAND>")]
    [Description("The manipulation command: replace, append, prepend, insert")]
    public string Command { get; set; } = string.Empty;

    [CommandOption("--file <PATH>")]
    [Description("Absolute path to the file to manipulate")]
    public string FilePath { get; set; } = string.Empty;

    [CommandOption("--text <CONTENT>")]
    [Description("The text content to use for the operation")]
    public string Text { get; set; } = string.Empty;

    [CommandOption("--old-text <TEXT>")]
    [Description("Text to replace (for replace command)")]
    public string? OldText { get; set; }

    [CommandOption("--line <NUMBER>")]
    [Description("Line number to insert before (for insert command, 1-based)")]
    public int LineNumber { get; set; } = 1;
}