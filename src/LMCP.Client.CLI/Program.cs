using LMCP.Client.CLI.Commands;
using Spectre.Console.Cli;

var app = new CommandApp();

app.Configure(config =>
{
    config.SetApplicationName("lmcp-client");
    config.AddCommand<ListToolsCommand>("list")
        .WithDescription("Lists available tools from an MCP server.");
    config.AddCommand<DebugCommand>("debug")
        .WithDescription("Performs comprehensive tool analysis and generates a debug JSON report.");
    config.AddCommand<ExtractCommand>("extract")
        .WithDescription("Test class extraction to a separate file using LMCP SSE tools.");
    config.AddCommand<MemoCommand>("memo")
        .WithDescription("Manage memos using LMCP SSE tools (add, search, list).");
    config.AddCommand<RoslynatorCommand>("roslynator")
        .WithDescription("Test and run Roslynator code analysis tools.");
    config.AddCommand<FileSearchCommand>("filesearch")
        .WithDescription("Search for files using LMCP MCP tools.");
    config.AddCommand<TextManipulationCommand>("textmanip")
        .WithDescription("Manipulate text in files using LMCP MCP tools.");
    config.AddCommand<CodeStructureCommand>("codestruct")
        .WithDescription("Analyze and manipulate C# code structure using LMCP MCP tools.");
    config.AddCommand<ComplexityCommand>("complexity")
        .WithDescription("Analyze code complexity metrics using LMCP MCP tools.");
    config.AddCommand<NuGetSecurityCommand>("nuget-security")
        .WithDescription("Analyze NuGet package security and licenses using LMCP MCP tools.");
    config.AddCommand<AssemblySecurityCommand>("assembly-security")
        .WithDescription("Analyze .NET assembly security using LMCP MCP tools.");
    config.AddCommand<SecretsDetectionCommand>("secrets-detection")
        .WithDescription("Detect secrets and sensitive information using LMCP MCP tools.");
    config.AddCommand<PerformanceProfilingCommand>("performance-profiling")
        .WithDescription("Profile code performance and identify bottlenecks using LMCP MCP tools.");
    config.AddCommand<ArchitectureComplianceCommand>("architecture-compliance")
        .WithDescription("Check architecture compliance and analyze patterns using LMCP MCP tools.");
    config.AddCommand<OwaspSecurityCommand>("owasp-security")
        .WithDescription("Analyze OWASP security vulnerabilities using LMCP MCP tools.");
    config.AddCommand<DotNetCommand>("dotnet")
        .WithDescription("Execute .NET CLI commands using LMCP MCP tools.");
    config.AddCommand<GitCommand>("git")
        .WithDescription("Execute Git version control operations using LMCP MCP tools.");
});

return await app.RunAsync(args);