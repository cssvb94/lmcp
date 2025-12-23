using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using Microsoft.Extensions.Caching.Memory;

namespace LMCP.Server.Services.Roslynator;

/// <summary>
///     Service for managing MSBuild workspaces and project discovery
/// </summary>
public class WorkspaceManager : IWorkspaceManager
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<WorkspaceManager> _logger;
    private readonly Dictionary<string, DateTime> _projectLastModified = new();
    private readonly Lazy<MSBuildWorkspace> _workspace;

    public WorkspaceManager(ILogger<WorkspaceManager> logger, IMemoryCache cache)
    {
        _logger = logger;
        _cache = cache;

        // Register MSBuild with proper error handling
        try
        {
            if (!MSBuildLocator.IsRegistered)
            {
                _logger.LogInformation("🔧 Registering MSBuild defaults");
                MSBuildLocator.RegisterDefaults();
            }
            else
            {
                _logger.LogDebug("🔧 MSBuild already registered");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Failed to register MSBuild defaults, will continue with available instances");
        }

        _workspace = new Lazy<MSBuildWorkspace>(CreateWorkspace);
    }

    /// <summary>
    ///     Gets the MSBuild workspace instance
    /// </summary>
    public MSBuildWorkspace Workspace => _workspace.Value;

    /// <summary>
    ///     Finds the containing project or solution for a file
    /// </summary>
    public Task<string?> FindContainingProjectAsync(string filePath)
    {
        var cacheKey = $"project:{filePath}";

        if (_cache.TryGetValue(cacheKey, out string? cachedProject)) return Task.FromResult<string?>(cachedProject);

        _logger.LogDebug("🔍 Finding containing project for {FilePath}", filePath);

        var fileInfo = new FileInfo(filePath);
        var directory = fileInfo.Directory;

        while (directory != null)
        {
            // Check for solution file first
            var solutionFiles = directory.GetFiles("*.sln");
            if (solutionFiles.Length > 0)
            {
                _cache.Set(cacheKey, solutionFiles[0].FullName, TimeSpan.FromMinutes(30));
                return Task.FromResult<string?>(solutionFiles[0].FullName);
            }

            // Check for project file
            var projectFiles = directory.GetFiles("*.csproj");
            if (projectFiles.Length > 0)
            {
                _cache.Set(cacheKey, projectFiles[0].FullName, TimeSpan.FromMinutes(30));
                return Task.FromResult<string?>(projectFiles[0].FullName);
            }

            directory = directory.Parent;
        }

        _logger.LogWarning("⚠️ No project or solution found for {FilePath}", filePath);
        return Task.FromResult<string?>(null);
    }

    /// <summary>
    ///     Loads a solution and returns the solution object
    /// </summary>
    public async Task<Solution?> LoadSolutionAsync(string solutionPath)
    {
        var cacheKey = $"solution:{solutionPath}:{GetFileLastModified(solutionPath)}";

        if (_cache.TryGetValue(cacheKey, out Solution? cachedSolution)) return cachedSolution;

        _logger.LogInformation("📂 Loading solution {SolutionPath}", solutionPath);

        try
        {
            var solution = await Workspace.OpenSolutionAsync(solutionPath);

            _cache.Set(cacheKey, solution, TimeSpan.FromMinutes(15));

            _logger.LogInformation("✅ Loaded solution with {ProjectCount} projects",
                solution.ProjectIds.Count);

            return solution;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to load solution {SolutionPath}", solutionPath);
            return null;
        }
    }

    /// <summary>
    ///     Loads a project and returns the project object
    /// </summary>
    public async Task<Project?> LoadProjectAsync(string projectPath)
    {
        var cacheKey = $"project:{projectPath}:{GetFileLastModified(projectPath)}";

        if (_cache.TryGetValue(cacheKey, out Project? cachedProject)) return cachedProject;

        _logger.LogInformation("📂 Loading project {ProjectPath}", projectPath);

        try
        {
            var project = await Workspace.OpenProjectAsync(projectPath);

            _cache.Set(cacheKey, project, TimeSpan.FromMinutes(15));

            _logger.LogInformation("✅ Loaded project {ProjectName}", project.Name);

            return project;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to load project {ProjectPath}", projectPath);
            return null;
        }
    }

    /// <summary>
    ///     Gets all documents in a solution
    /// </summary>
    public async Task<List<Document>> GetAllDocumentsAsync(string solutionPath)
    {
        var solution = await LoadSolutionAsync(solutionPath);
        if (solution == null) return new List<Document>();

        var documents = new List<Document>();

        foreach (var project in solution.Projects)
            foreach (var document in project.Documents)
                if (document.FilePath != null && document.FilePath.EndsWith(".cs"))
                    documents.Add(document);

        _logger.LogDebug("📄 Found {DocumentCount} C# documents in solution", documents.Count);
        return documents;
    }

    /// <summary>
    ///     Gets all documents in a project
    /// </summary>
    public async Task<List<Document>> GetProjectDocumentsAsync(string projectPath)
    {
        var project = await LoadProjectAsync(projectPath);
        if (project == null) return new List<Document>();

        var documents = project.Documents
            .Where(doc => doc.FilePath != null && doc.FilePath.EndsWith(".cs"))
            .ToList();

        _logger.LogDebug("📄 Found {DocumentCount} C# documents in project", documents.Count);
        return documents;
    }

    /// <summary>
    ///     Finds a document by file path in a solution
    /// </summary>
    public async Task<Document?> FindDocumentAsync(string solutionPath, string filePath)
    {
        var solution = await LoadSolutionAsync(solutionPath);
        if (solution == null) return null;

        var absolutePath = Path.GetFullPath(filePath);

        foreach (var project in solution.Projects)
        {
            var document = project.Documents.FirstOrDefault(doc =>
                doc.FilePath != null && Path.GetFullPath(doc.FilePath) == absolutePath);

            if (document != null) return document;
        }

        return null;
    }

    /// <summary>
    ///     Gets the compilation for a project
    /// </summary>
    public async Task<Compilation?> GetCompilationAsync(string projectPath)
    {
        var project = await LoadProjectAsync(projectPath);
        if (project == null) return null;

        try
        {
            return await project.GetCompilationAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to get compilation for project {ProjectPath}", projectPath);
            return null;
        }
    }

    /// <summary>
    ///     Validates if a file is a C# file that can be analyzed
    /// </summary>
    public bool IsValidCSharpFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        return filePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) &&
               File.Exists(filePath);
    }

    /// <summary>
    ///     Validates if a path is a valid project or solution file
    /// </summary>
    public bool IsValidProjectOrSolution(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        return (path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".sln", StringComparison.OrdinalIgnoreCase)) &&
               File.Exists(path);
    }

    /// <summary>
    ///     Gets workspace statistics
    /// </summary>
    public Dictionary<string, object> GetWorkspaceStats()
    {
        var stats = new Dictionary<string, object>
        {
            ["MSBuildRegistered"] = MSBuildLocator.IsRegistered,
            ["MSBuildInstances"] = MSBuildLocator.QueryVisualStudioInstances().Count(),
            ["WorkspaceOpen"] = _workspace.IsValueCreated,
            ["CachedProjects"] = _projectLastModified.Count,
            ["Timestamp"] = DateTime.UtcNow
        };

        if (_workspace.IsValueCreated)
            try
            {
                var currentSolution = Workspace.CurrentSolution;
                var documentCount = 0;
                foreach (var projectId in currentSolution.ProjectIds)
                {
                    var project = currentSolution.GetProject(projectId);
                    if (project != null) documentCount += project.DocumentIds.Count;
                }

                stats["SolutionProjects"] = currentSolution.ProjectIds.Count;
                stats["SolutionDocuments"] = documentCount;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "⚠️ Failed to get current solution stats");
                stats["WorkspaceError"] = ex.Message;
            }

        return stats;
    }

    /// <summary>
    ///     Clears the workspace cache
    /// </summary>
    public void ClearCache()
    {
        _logger.LogInformation("🧹 Clearing workspace cache");
        _cache.Remove("workspace_stats");
        _projectLastModified.Clear();

        // Remove all cached items with specific keys
        var keysToRemove = new List<string>();

        // This is a simplified approach - in production you might want to track cache keys differently
        foreach (var entry in _projectLastModified)
        {
            keysToRemove.Add($"project:{entry.Key}");
            keysToRemove.Add($"solution:{entry.Key}");
        }

        foreach (var key in keysToRemove) _cache.Remove(key);
    }

    /// <summary>
    ///     Closes the workspace and cleans up resources
    /// </summary>
    public void Dispose()
    {
        if (_workspace.IsValueCreated)
        {
            _logger.LogInformation("🔧 Closing MSBuild workspace");
            _workspace.Value.Dispose();
        }
    }

    private MSBuildWorkspace CreateWorkspace()
    {
        _logger.LogInformation("🔧 Creating MSBuild workspace");

        var properties = new Dictionary<string, string>
        {
            { "AlwaysUseNETSdkDefaults", "true" },
            { "DesignTimeBuild", "true" },
            { "BuildProjectReferences", "false" }, // Faster for analysis
            { "SkipInvalidConfigurations", "true" }
        };

        var workspace = MSBuildWorkspace.Create(properties);

        // Subscribe to workspace failures for logging
        workspace.WorkspaceFailed += (sender, args) =>
        {
            _logger.LogWarning("⚠️ Workspace warning: {DiagnosticMessage}",
                args.Diagnostic.Message);
        };

        return workspace;
    }

    private DateTime GetFileLastModified(string filePath)
    {
        try
        {
            return File.GetLastWriteTimeUtc(filePath);
        }
        catch
        {
            return DateTime.UtcNow;
        }
    }
}