using Spectre.Console.Cli;
using System.ComponentModel;

namespace LMCP.Client.CLI.Models;

public class DotNetOptions : CommandSettings
{
    [CommandArgument(0, "<COMMAND>")]
    [Description("The dotnet command: build, test, format, add-package, restore, publish")]
    public string Command { get; set; } = string.Empty;

    [CommandOption("--project <PATH>")]
    [Description("Path to the project (.csproj) or solution (.sln) file")]
    public string? ProjectPath { get; set; }

    [CommandOption("--configuration <CONFIG>")]
    [Description("Build/test/publish configuration (Debug, Release, etc.)")]
    public string? Configuration { get; set; }

    [CommandOption("--framework <FRAMEWORK>")]
    [Description("Target framework (e.g., net8.0, net10.0)")]
    public string? Framework { get; set; }

    [CommandOption("--output <PATH>")]
    [Description("Output directory for build/publish artifacts")]
    public string? OutputDir { get; set; }

    [CommandOption("--runtime <RUNTIME>")]
    [Description("Runtime identifier (e.g., win-x64, linux-x64)")]
    public string? Runtime { get; set; }

    [CommandOption("--filter <FILTER>")]
    [Description("Test filter expression")]
    public string? Filter { get; set; }

    [CommandOption("--format <FORMAT>")]
    [Description("Format type for format command (whitespace, style, analyzers, all) or output format for test command (console, trx, html)")]
    public string? Format { get; set; }

    [CommandOption("--results-file <PATH>")]
    [Description("Output file path for test results")]
    public string? ResultsFile { get; set; }

    [CommandOption("--package <PACKAGE>")]
    [Description("Package name and optional version (e.g., 'Newtonsoft.Json' or 'Newtonsoft.Json/13.0.1')")]
    public string? Package { get; set; }

    [CommandOption("--version <VERSION>")]
    [Description("Package version (if not specified in package name)")]
    public string? Version { get; set; }

    [CommandOption("--source <SOURCE>")]
    [Description("Package source URL or name")]
    public string? Source { get; set; }

    [CommandOption("--self-contained")]
    [Description("Publish as self-contained application")]
    public bool SelfContained { get; set; }

    [CommandOption("--fix")]
    [Description("Fix formatting issues automatically")]
    public bool Fix { get; set; }

    [CommandOption("--options <OPTIONS>")]
    [Description("Additional command options as space-separated string")]
    public string? AdditionalOptions { get; set; }
}