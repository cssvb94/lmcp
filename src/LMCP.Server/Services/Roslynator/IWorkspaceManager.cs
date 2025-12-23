using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;

namespace LMCP.Server.Services.Roslynator;

public interface IWorkspaceManager
{
    MSBuildWorkspace Workspace { get; }
    Task<string?> FindContainingProjectAsync(string filePath);
    Task<Solution?> LoadSolutionAsync(string solutionPath);
    Task<Project?> LoadProjectAsync(string projectPath);
    Task<List<Document>> GetAllDocumentsAsync(string solutionPath);
    Task<List<Document>> GetProjectDocumentsAsync(string projectPath);
    Task<Document?> FindDocumentAsync(string solutionPath, string filePath);
    Task<Compilation?> GetCompilationAsync(string projectPath);
    bool IsValidCSharpFile(string filePath);
    bool IsValidProjectOrSolution(string path);
    Dictionary<string, object> GetWorkspaceStats();
    void ClearCache();
    void Dispose();
}