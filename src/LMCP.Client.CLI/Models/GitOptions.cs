using Spectre.Console.Cli;
using System.ComponentModel;

namespace LMCP.Client.CLI.Models;

public class GitOptions : CommandSettings
{
    [CommandArgument(0, "<COMMAND>")]
    [Description("The git command: status, add, commit, push, pull, log")]
    public string Command { get; set; } = string.Empty;

    [CommandOption("--repo <PATH>")]
    [Description("Path to the git repository")]
    public string? RepoPath { get; set; }

    [CommandOption("--files <FILES>")]
    [Description("Files to add (comma-separated, or use '.' for all)")]
    public string? Files { get; set; }

    [CommandOption("--message <MESSAGE>")]
    [Description("Commit message")]
    public string? Message { get; set; }

    [CommandOption("--remote <REMOTE>")]
    [Description("Remote name (default: origin)")]
    public string? Remote { get; set; }

    [CommandOption("--branch <BRANCH>")]
    [Description("Branch name")]
    public string? Branch { get; set; }

    [CommandOption("--author <AUTHOR>")]
    [Description("Author filter for log")]
    public string? Author { get; set; }

    [CommandOption("--range <RANGE>")]
    [Description("Branch or commit range for log")]
    public string? Range { get; set; }

    [CommandOption("--max-count <COUNT>")]
    [Description("Maximum number of commits to show in log (default: 10)")]
    public int? MaxCount { get; set; }

    [CommandOption("--commit-all")]
    [Description("Commit all modified files")]
    public bool CommitAll { get; set; }
}