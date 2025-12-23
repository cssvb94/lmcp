using System.ComponentModel;
using Spectre.Console.Cli;

namespace LMCP.Client.CLI.Models;

public class ListOptions : CommandSettings
{
    [CommandOption("-u|--url <URL>")]
    [Description("The MCP server SSE endpoint URL (e.g., http://localhost:5000/sse)")]
    [DefaultValue("http://localhost:5000/sse")]
    public string Url { get; set; } = "http://localhost:5000/sse";
}