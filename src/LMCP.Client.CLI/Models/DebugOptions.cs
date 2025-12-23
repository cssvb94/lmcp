using System.ComponentModel;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Models;

public class DebugOptions : CommandSettings
{
    [CommandOption("-u|--url <URL>")]
    [Description("The MCP server SSE endpoint URL")]
    [DefaultValue("http://localhost:5000/sse")]
    public string Url { get; set; } = "http://localhost:5000/sse";

    [CommandOption("-s|--source <PATH>")]
    [Description("Path to the server tools source directory")]
    [DefaultValue("src/LMCP.Server/Tools")]
    public string SourcePath { get; set; } = "src/LMCP.Server/Tools";

    [CommandOption("-o|--output <PATH>")]
    [Description("Path to save the JSON debug report")]
    public string? OutputFile { get; set; }

    [CommandOption("-t|--test")]
    [Description("Attempt to run basic tests on tools")]
    public bool RunTests { get; set; }
}