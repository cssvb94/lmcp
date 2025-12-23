using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using LMCP.Core.Models.Memory;
using LMCP.Server.Services.Memory;
using LMCP.Server.Logging;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;

namespace LMCP.Server.Tools;

/// <summary>
///     MCP Tools for memo management with semantic search capabilities
/// </summary>
[McpServerToolType]
public class MemoTool : ToolLoggingBase
{
    private readonly IMemoryService _memoryService;

    public MemoTool(IMemoryService memoryService, ILogger<MemoTool> logger)
        : base(logger, "MemoTool")
    {
        _memoryService = memoryService;
    }

    [McpServerTool]
    [Description("Add a new memory entry with automatic semantic indexing")]
    public async Task<MemoryOperationResult> AddMemoryAsync(
        [Description("Absolute path to the project root directory")]
        string projectPath,
        [Description("The memory content to store")]
        string content,
        [Description("Hierarchical tags for categorization (e.g., 'work.project.bugs')")]
        string[]? tags = null,
        [Description("Additional metadata as JSON string")]
        string? metadataJson = null,
        [Description("Source identifier for this memory")]
        string? source = null,
        [Description("Importance score (0-10) for prioritization")]
        int importance = 5,
        ILogger<MemoTool>? logger = null)
    {
        if (logger != null)
            logger.LogInformation("🔨 AddMemory tool called with content length: {Length}, tags: {Tags}",
                content?.Length ?? 0, tags?.Length ?? 0);

        try
        {
            // Validate required parameters
            if (string.IsNullOrWhiteSpace(projectPath))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "AddMemory",
                    ErrorMessage = "Project path is required. Please provide the absolute path to your project root directory."
                };

            if (string.IsNullOrWhiteSpace(content))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "AddMemory",
                    ErrorMessage = "Content is required. Please provide the memory content to store."
                };

            if (!Directory.Exists(projectPath))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "AddMemory",
                    ErrorMessage = $"Project directory does not exist: '{projectPath}'. Please verify the path and ensure the directory is accessible."
                };

            // Parse metadata from JSON if provided
            Dictionary<string, object>? metadata = null;
            if (!string.IsNullOrWhiteSpace(metadataJson))
                try
                {
                    metadata = JsonSerializer.Deserialize<Dictionary<string, object>>(metadataJson);
                }
                catch (Exception ex)
                {
                    if (logger != null) logger.LogWarning("⚠️ Failed to parse metadata JSON: {Error}", ex.Message);
                }

            var result = await _memoryService.AddMemoryAsync(
                projectPath,
                content ?? string.Empty,
                tags?.ToList(),
                metadata,
                source,
                importance);

            if (result.Success)
            {
                if (logger != null)
                    logger.LogInformation("✅ AddMemory completed: {Id} in {ElapsedMs}ms",
                        result.MemoryId, result.ExecutionTime.TotalMilliseconds);
            }
            else
            {
                if (logger != null) logger.LogWarning("⚠️ AddMemory failed: {Error}", result.ErrorMessage);
            }

            return result;
        }
        catch (Exception ex)
        {
            if (logger != null) logger.LogError("❌ AddMemory error: {Error}", ex.Message);

            return new MemoryOperationResult
            {
                Success = false,
                Operation = "AddMemory",
                ErrorMessage = ex.Message,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    [McpServerTool]
    [Description("Get a specific memory entry by its unique ID")]
    public async Task<MemoryOperationResult> GetMemoryByIdAsync(
        [Description("Absolute path to the project root directory")]
        string projectPath,
        [Description("The unique identifier of memory")]
        string id,
        ILogger<MemoTool>? logger = null)
    {
        if (logger != null) logger.LogInformation("🔨 GetMemoryById tool called with ID: {Id}", id);

        try
        {
            // Validate project path
            if (string.IsNullOrWhiteSpace(projectPath))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "GetMemoryById",
                    ErrorMessage = "Project path is required. Please provide the absolute path to your project root directory."
                };

            if (!Directory.Exists(projectPath))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "GetMemoryById",
                    ErrorMessage = $"Project directory does not exist: '{projectPath}'. Please verify the path and ensure the directory is accessible."
                };

            if (!Guid.TryParse(id, out var guidId))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "GetMemoryById",
                    ErrorMessage = "Invalid memory ID format",
                    ExecutionTime = TimeSpan.Zero
                };

            var result = await _memoryService.GetMemoryByIdAsync(projectPath, guidId);

            if (result.Success)
            {
                if (logger != null)
                    logger.LogInformation("✅ GetMemoryById retrieved memory {Id} in {ElapsedMs}ms",
                        id, result.ExecutionTime.TotalMilliseconds);
            }
            else
            {
                if (logger != null) logger.LogWarning("⚠️ GetMemoryById failed: {Error}", result.ErrorMessage);
            }

            return result;
        }
        catch (Exception ex)
        {
            if (logger != null) logger.LogError("❌ GetMemoryById error: {Error}", ex.Message);

            return new MemoryOperationResult
            {
                Success = false,
                Operation = "GetMemoryById",
                ErrorMessage = ex.Message,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    [McpServerTool]
    [Description("Search memories using natural language queries with semantic similarity")]
    public async Task<MemorySearchResponse> SearchMemoriesAsync(
        [Description("Absolute path to the project root directory")]
        string projectPath,
        [Description("Natural language search query")]
        string query,
        [Description("Maximum number of results to return")]
        int limit = 10,
        [Description("Similarity threshold (0.0-1.0) for matching")]
        double threshold = 0.7,
        [Description("Filter by hierarchical tags")]
        string[]? tags = null,
        [Description("Tag matching mode: 'all' or 'any'")]
        string tagMatchMode = "any",
        HttpContext? httpContext = null)
    {
        var parameters = new
        {
            projectPath,
            query,
            limit,
            threshold,
            tags,
            tagMatchMode
        };

        return await ExecuteWithFullContextAsync("SearchMemories", async () =>
        {
            // Validate project path
            if (string.IsNullOrWhiteSpace(projectPath))
                return new MemorySearchResponse
                {
                    Query = query ?? string.Empty,
                    Success = false,
                    ErrorMessage = "Project path is required. Please provide the absolute path to your project root directory."
                };

            if (!Directory.Exists(projectPath))
                return new MemorySearchResponse
                {
                    Query = query ?? string.Empty,
                    Success = false,
                    ErrorMessage = $"Project directory does not exist: '{projectPath}'. Please verify the path and ensure the directory is accessible."
                };

            LogToolDebug("SearchMemories", "Executing semantic search",
                new { ProjectPath = projectPath, Query = query, Limit = limit, Threshold = threshold });

            var result = await _memoryService.SearchMemoriesAsync(
                projectPath,
                query ?? string.Empty,
                Math.Max(1, Math.Min(limit, 100)), // Clamp between 1-100
                Math.Max(0.0, Math.Min(1.0, threshold)), // Clamp between 0-1
                tags?.ToList(),
                tagMatchMode ?? "any");

            if (result.Success && result.Results.Any())
            {
                LogToolDebug("SearchMemories", "Search completed successfully",
                    new { ResultCount = result.Results.Count, SearchTime = result.SearchTime.TotalMilliseconds });
            }

            return result;
        }, parameters, httpContext);
    }

    [McpServerTool]
    [Description("Update an existing memory entry with new content, tags, or metadata")]
    public async Task<MemoryOperationResult> UpdateMemoryAsync(
        [Description("Absolute path to the project root directory")]
        string projectPath,
        [Description("The unique identifier of memory to update")]
        string id,
        [Description("New content for memory")]
        string? content = null,
        [Description("New hierarchical tags")] string[]? tags = null,
        [Description("New metadata as JSON string")]
        string? metadataJson = null,
        [Description("New importance score (0-10)")]
        int? importance = null,
        ILogger<MemoTool>? logger = null)
    {
        if (logger != null)
            logger.LogInformation(
                "🔨 UpdateMemory tool called with ID: {Id}, hasContent: {HasContent}, hasTags: {HasTags}",
                id, !string.IsNullOrWhiteSpace(content), tags?.Length > 0);

        try
        {
            // Validate project path
            if (string.IsNullOrWhiteSpace(projectPath))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "UpdateMemory",
                    ErrorMessage = "Project path is required. Please provide the absolute path to your project root directory."
                };

            if (!Directory.Exists(projectPath))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "UpdateMemory",
                    ErrorMessage = $"Project directory does not exist: '{projectPath}'. Please verify the path and ensure the directory is accessible."
                };

            if (!Guid.TryParse(id, out var guidId))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "UpdateMemory",
                    ErrorMessage = "Invalid memory ID format",
                    ExecutionTime = TimeSpan.Zero
                };

            // Parse metadata from JSON if provided
            Dictionary<string, object>? metadata = null;
            if (!string.IsNullOrWhiteSpace(metadataJson))
                try
                {
                    metadata = JsonSerializer.Deserialize<Dictionary<string, object>>(metadataJson);
                }
                catch (Exception ex)
                {
                    if (logger != null) logger.LogWarning("⚠️ Failed to parse metadata JSON: {Error}", ex.Message);
                }

            var result = await _memoryService.UpdateMemoryAsync(projectPath, guidId, content, tags?.ToList(), metadata, importance);

            if (result.Success)
            {
                if (logger != null)
                    logger.LogInformation("✅ UpdateMemory completed for {Id} in {ElapsedMs}ms",
                        id, result.ExecutionTime.TotalMilliseconds);
            }
            else
            {
                if (logger != null) logger.LogWarning("⚠️ UpdateMemory failed: {Error}", result.ErrorMessage);
            }

            return result;
        }
        catch (Exception ex)
        {
            if (logger != null) logger.LogError("❌ UpdateMemory error: {Error}", ex.Message);

            return new MemoryOperationResult
            {
                Success = false,
                Operation = "UpdateMemory",
                ErrorMessage = ex.Message,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    [McpServerTool]
    [Description("Delete a memory entry permanently")]
    public async Task<MemoryOperationResult> DeleteMemoryAsync(
        [Description("Absolute path to the project root directory")]
        string projectPath,
        [Description("The unique identifier of memory to delete")]
        string id,
        ILogger<MemoTool>? logger = null)
    {
        if (logger != null) logger.LogInformation("🔨 DeleteMemory tool called with ID: {Id}", id);

        try
        {
            // Validate project path
            if (string.IsNullOrWhiteSpace(projectPath))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "DeleteMemory",
                    ErrorMessage = "Project path is required. Please provide the absolute path to your project root directory."
                };

            if (!Directory.Exists(projectPath))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "DeleteMemory",
                    ErrorMessage = $"Project directory does not exist: '{projectPath}'. Please verify the path and ensure the directory is accessible."
                };

            if (!Guid.TryParse(id, out var guidId))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "DeleteMemory",
                    ErrorMessage = "Invalid memory ID format",
                    ExecutionTime = TimeSpan.Zero
                };

            var result = await _memoryService.DeleteMemoryAsync(projectPath, guidId);

            if (result.Success)
            {
                if (logger != null)
                    logger.LogInformation("✅ DeleteMemory completed for {Id} in {ElapsedMs}ms",
                        id, result.ExecutionTime.TotalMilliseconds);
            }
            else
            {
                if (logger != null) logger.LogWarning("⚠️ DeleteMemory failed: {Error}", result.ErrorMessage);
            }

            return result;
        }
        catch (Exception ex)
        {
            if (logger != null) logger.LogError("❌ DeleteMemory error: {Error}", ex.Message);

            return new MemoryOperationResult
            {
                Success = false,
                Operation = "DeleteMemory",
                ErrorMessage = ex.Message,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }

    [McpServerTool]
    [Description("Search memories by hierarchical tags with support for parent/child relationships")]
    public async Task<MemorySearchResponse> SearchByTagsAsync(
        [Description("Absolute path to the project root directory")]
        string projectPath,
        [Description("Tags to search for with hierarchical matching")]
        string[] tags,
        [Description("Tag matching mode: 'all' (must match all tags) or 'any' (match any tag)")]
        string mode = "any",
        [Description("Maximum number of results to return")]
        int limit = 20,
        ILogger<MemoTool>? logger = null)
    {
        if (logger != null)
            logger.LogInformation("🔨 SearchByTags tool called with tags: [{Tags}], mode: {Mode}, limit: {Limit}",
                string.Join(", ", tags ?? Array.Empty<string>()), mode, limit);

        try
        {
            // Validate project path
            if (string.IsNullOrWhiteSpace(projectPath))
                return new MemorySearchResponse
                {
                    Query = "tags:",
                    Success = false,
                    ErrorMessage = "Project path is required. Please provide the absolute path to your project root directory."
                };

            if (!Directory.Exists(projectPath))
                return new MemorySearchResponse
                {
                    Query = "tags:",
                    Success = false,
                    ErrorMessage = $"Project directory does not exist: '{projectPath}'. Please verify the path and ensure the directory is accessible."
                };

            var tagList = (tags ?? Array.Empty<string>()).ToList();
            if (!tagList.Any())
                return new MemorySearchResponse
                {
                    Query = "tags:",
                    Success = false,
                    ErrorMessage = "At least one tag must be provided",
                    SearchTime = TimeSpan.Zero
                };

            var result =
                await _memoryService.SearchByTagsAsync(projectPath, tagList, mode ?? "any", Math.Max(1, Math.Min(limit, 100)));

            if (result.Success)
            {
                if (logger != null)
                    logger.LogInformation("✅ SearchByTags found {Count} results in {ElapsedMs}ms",
                        result.Results.Count, result.SearchTime.TotalMilliseconds);
            }
            else
            {
                if (logger != null) logger.LogWarning("⚠️ SearchByTags failed: {Error}", result.ErrorMessage);
            }

            return result;
        }
        catch (Exception ex)
        {
            if (logger != null) logger.LogError("❌ SearchByTags error: {Error}", ex.Message);

            return new MemorySearchResponse
            {
                Query = $"tags:{string.Join(",", tags ?? Array.Empty<string>())}",
                Success = false,
                ErrorMessage = ex.Message,
                SearchTime = TimeSpan.Zero
            };
        }
    }

    [McpServerTool]
    [Description("Find memories that are semantically related to a reference memory")]
    public async Task<MemorySearchResponse> RelatedMemoriesAsync(
        [Description("Absolute path to the project root directory")]
        string projectPath,
        [Description("The unique identifier of reference memory")]
        string id,
        [Description("Maximum number of related memories to return")]
        int limit = 5,
        ILogger<MemoTool>? logger = null)
    {
        if (logger != null)
            logger.LogInformation("🔨 RelatedMemories tool called with reference ID: {Id}, limit: {Limit}", id, limit);

        try
        {
            // Validate project path
            if (string.IsNullOrWhiteSpace(projectPath))
                return new MemorySearchResponse
                {
                    Query = $"related-to:{id}",
                    Success = false,
                    ErrorMessage = "Project path is required. Please provide the absolute path to your project root directory."
                };

            if (!Directory.Exists(projectPath))
                return new MemorySearchResponse
                {
                    Query = $"related-to:{id}",
                    Success = false,
                    ErrorMessage = $"Project directory does not exist: '{projectPath}'. Please verify the path and ensure the directory is accessible."
                };

            if (!Guid.TryParse(id, out var guidId))
                return new MemorySearchResponse
                {
                    Query = $"related-to:{id}",
                    Success = false,
                    ErrorMessage = "Invalid memory ID format",
                    SearchTime = TimeSpan.Zero
                };

            var result = await _memoryService.RelatedMemoriesAsync(projectPath, guidId, Math.Max(1, Math.Min(limit, 20)));

            if (result.Success)
            {
                if (logger != null)
                    logger.LogInformation("✅ RelatedMemories found {Count} results in {ElapsedMs}ms",
                        result.Results.Count, result.SearchTime.TotalMilliseconds);
            }
            else
            {
                if (logger != null) logger.LogWarning("⚠️ RelatedMemories failed: {Error}", result.ErrorMessage);
            }

            return result;
        }
        catch (Exception ex)
        {
            if (logger != null) logger.LogError("❌ RelatedMemories error: {Error}", ex.Message);

            return new MemorySearchResponse
            {
                Query = $"related-to:{id}",
                Success = false,
                ErrorMessage = ex.Message,
                SearchTime = TimeSpan.Zero
            };
        }
    }

    [McpServerTool]
    [Description("List all memories with optional filtering and sorting")]
    public async Task<MemorySearchResponse> ListMemoriesAsync(
        [Description("Absolute path to the project root directory")]
        string projectPath,
        [Description("Filter criteria as JSON string (e.g., '{\"source\": \"notes\", \"minImportance\": 5}')")]
        string? filterJson = null,
        [Description("Sort field: 'created', 'updated', 'importance', 'accessed'")]
        string sortBy = "created",
        [Description("Sort order: 'asc' or 'desc'")]
        string sortOrder = "desc",
        [Description("Maximum number of results to return")]
        int limit = 20,
        ILogger<MemoTool>? logger = null)
    {
        if (logger != null)
            logger.LogInformation(
                "🔨 ListMemories tool called with sortBy: {SortBy}, sortOrder: {SortOrder}, limit: {Limit}",
                sortBy, sortOrder, limit);

        try
        {
            // Validate project path
            if (string.IsNullOrWhiteSpace(projectPath))
                return new MemorySearchResponse
                {
                    Query = "list-all",
                    Success = false,
                    ErrorMessage = "Project path is required. Please provide the absolute path to your project root directory."
                };

            if (!Directory.Exists(projectPath))
                return new MemorySearchResponse
                {
                    Query = "list-all",
                    Success = false,
                    ErrorMessage = $"Project directory does not exist: '{projectPath}'. Please verify the path and ensure the directory is accessible."
                };

            // Parse filter from JSON if provided
            Dictionary<string, object>? filter = null;
            if (!string.IsNullOrWhiteSpace(filterJson))
                try
                {
                    filter = JsonSerializer.Deserialize<Dictionary<string, object>>(filterJson);
                }
                catch (Exception ex)
                {
                    if (logger != null) logger.LogWarning("⚠️ Failed to parse filter JSON: {Error}", ex.Message);
                }

            var result =
                await _memoryService.ListMemoriesAsync(projectPath, filter, sortBy, sortOrder, Math.Max(1, Math.Min(limit, 100)));

            if (result.Success)
            {
                if (logger != null)
                    logger.LogInformation("✅ ListMemories found {Count} results in {ElapsedMs}ms",
                        result.Results.Count, result.SearchTime.TotalMilliseconds);
            }
            else
            {
                if (logger != null) logger.LogWarning("⚠️ ListMemories failed: {Error}", result.ErrorMessage);
            }

            return result;
        }
        catch (Exception ex)
        {
            if (logger != null) logger.LogError("❌ ListMemories error: {Error}", ex.Message);

            return new MemorySearchResponse
            {
                Query = "list-all",
                Success = false,
                ErrorMessage = ex.Message,
                SearchTime = TimeSpan.Zero
            };
        }
    }

    [McpServerTool]
    [Description("Get memory system statistics and health information")]
    public async Task<MemoryStatsResult> GetMemoryStatsAsync(
        [Description("Absolute path to the project root directory")]
        string projectPath,
        ILogger<MemoTool>? logger = null)
    {
        if (logger != null) logger.LogInformation("🔨 GetMemoryStats tool called");

        var result = new MemoryStatsResult();
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Validate project path
            if (string.IsNullOrWhiteSpace(projectPath))
            {
                result.Success = false;
                result.ErrorMessage = "Project path is required. Please provide the absolute path to your project root directory.";
                return result;
            }

            if (!Directory.Exists(projectPath))
            {
                result.Success = false;
                result.ErrorMessage = $"Project directory does not exist: '{projectPath}'. Please verify the path and ensure the directory is accessible.";
                return result;
            }

            var stats = await _memoryService.GetStatsAsync(projectPath);
            var isHealthy = await _memoryService.IsHealthyAsync();

            result.Stats = stats;
            result.SystemHealthy = isHealthy;
            result.Success = true;

            if (logger != null)
                logger.LogInformation("✅ GetMemoryStats completed, system healthy: {Healthy}", isHealthy);

            result.ExecutionTime = stopwatch.Elapsed;
            return result;
        }
        catch (Exception ex)
        {
            if (logger != null) logger.LogError("❌ GetMemoryStats error: {Error}", ex.Message);

            result.Success = false;
            result.ErrorMessage = ex.Message;
            result.ExecutionTime = stopwatch.Elapsed;
            return result;
        }
    }

    [McpServerTool]
    [Description("Rebuild the memory index and optimize storage")]
    public async Task<MemoryOperationResult> RebuildIndexAsync(
        [Description("Absolute path to the project root directory")]
        string projectPath,
        ILogger<MemoTool>? logger = null)
    {
        if (logger != null) logger.LogInformation("🔨 RebuildIndex tool called");

        try
        {
            // Validate project path
            if (string.IsNullOrWhiteSpace(projectPath))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "RebuildIndex",
                    ErrorMessage = "Project path is required. Please provide the absolute path to your project root directory."
                };

            if (!Directory.Exists(projectPath))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "RebuildIndex",
                    ErrorMessage = $"Project directory does not exist: '{projectPath}'. Please verify the path and ensure the directory is accessible."
                };

            var result = await _memoryService.RebuildIndexAsync(projectPath);

            if (result.Success)
            {
                if (logger != null)
                    logger.LogInformation("✅ RebuildIndex completed in {ElapsedMs}ms",
                        result.ExecutionTime.TotalMilliseconds);
            }
            else
            {
                if (logger != null) logger.LogWarning("⚠️ RebuildIndex failed: {Error}", result.ErrorMessage);
            }

            return result;
        }
        catch (Exception ex)
        {
            if (logger != null) logger.LogError("❌ RebuildIndex error: {Error}", ex.Message);

            return new MemoryOperationResult
            {
                Success = false,
                Operation = "RebuildIndex",
                ErrorMessage = ex.Message,
                ExecutionTime = TimeSpan.Zero
            };
        }
    }
}