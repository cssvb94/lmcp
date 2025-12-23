using System.ComponentModel;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Models;

public class MemoOptions : CommandSettings
{
    [CommandArgument(0, "<SUBCOMMAND>")]
    [Description("Subcommand: add, search, or list")]
    public string Subcommand { get; set; } = string.Empty;

    // Add options
    [CommandOption("--content <TEXT>")]
    [Description("Memo content for add subcommand")]
    public string? Content { get; set; }

    [CommandOption("--tags <TAGS>")]
    [Description("Comma-separated tags for add subcommand")]
    public string? Tags { get; set; }

    [CommandOption("--importance <SCORE>")]
    [Description("Importance score (0-10) for add subcommand")]
    [DefaultValue(5)]
    public int Importance { get; set; } = 5;

    // Search options
    [CommandOption("--query <TEXT>")]
    [Description("Search query for search subcommand")]
    public string? Query { get; set; }

    [CommandOption("--limit <NUMBER>")]
    [Description("Maximum results for search/list subcommands")]
    [DefaultValue(10)]
    public int Limit { get; set; } = 10;

    [CommandOption("--threshold <VALUE>")]
    [Description("Similarity threshold (0.0-1.0) for search subcommand")]
    [DefaultValue(0.7)]
    public double Threshold { get; set; } = 0.7;
}