using System.ComponentModel;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Models;

/// <summary>
///     Options for the test-data command
/// </summary>
public class TestDataOptions : CommandSettings
{
    [CommandArgument(0, "<ACTION>")]
    [Description("Action to perform: list, validate, generate, info, path, create")]
    public string Action { get; set; } = string.Empty;

    [CommandArgument(1, "[TARGET]")]
    [Description("Target file path for info/create actions (format: category/filename)")]
    public string? Target { get; set; }
}