using System.Diagnostics;
using LMCP.Core.Models.Memory;
using LMCP.Server.Configuration;
using LMCP.Server.Services.AI;
using LMCP.Server.Services.Search;
using LMCP.Server.Services.Storage;

namespace LMCP.Server.Services.Memory;

/// <summary>
///     Core memory service orchestrator that coordinates storage, embeddings, and search
/// </summary>
public class MemoryService : IMemoryService
{
    private readonly IEmbeddingService _embeddingService;
    private readonly ILogger<MemoryService> _logger;
    private readonly ISemanticSearchService _semanticSearch;
    private readonly IMemoryStorage _storage;

    public MemoryService(
        IMemoryStorage storage,
        IEmbeddingService embeddingService,
        ISemanticSearchService semanticSearch,
        ILogger<MemoryService> logger)
    {
        _storage = storage;
        _embeddingService = embeddingService;
        _semanticSearch = semanticSearch;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        try
        {
            _logger.LogInformation("🚀 Initializing memory service...");

            var stopwatch = Stopwatch.StartNew();

            // Initialize storage
            await _storage.InitializeAsync();

            // Check embedding service health
            var isHealthy = await _embeddingService.IsHealthyAsync();
            if (!isHealthy)
                _logger.LogWarning("⚠️ Embedding service is not healthy. Semantic search may not work.");
            else
                _logger.LogInformation("✅ Embedding service is healthy");

            stopwatch.Stop();
            _logger.LogInformation("✅ Memory service initialized in {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Failed to initialize memory service: {Error}", ex.Message);
            throw;
        }
    }

    public async Task<MemoryOperationResult> AddMemoryAsync(
        string projectPath,
        string content,
        List<string>? tags = null,
        Dictionary<string, object>? metadata = null,
        string? source = null,
        int importance = 5)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("➕ Adding memory with {TagCount} tags", tags?.Count ?? 0);

            // Validate input
            if (string.IsNullOrWhiteSpace(content))
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "AddMemory",
                    ErrorMessage = "Content cannot be empty",
                    ExecutionTime = stopwatch.Elapsed
                };

            // Create memory entry
            var memory = new MemoryEntry
            {
                Content = content.Trim(),
                Tags = ProcessTags(tags ?? new List<string>()),
                Metadata = metadata ?? new Dictionary<string, object>(),
                Source = source,
                Importance = Math.Max(0, Math.Min(10, importance)) // Clamp between 0-10
            };

            // Generate embedding
            try
            {
                memory.Embedding = await _embeddingService.GenerateEmbeddingAsync(content);
                _logger.LogDebug("🧠 Generated embedding with {Dimensions} dimensions", memory.Embedding.Length);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("⚠️ Failed to generate embedding: {Error}", ex.Message);
                // Continue without embedding - memory can still be stored but won't be searchable semantically
            }

            // Store memory
            await _storage.StoreAsync(projectPath, memory);

            stopwatch.Stop();

            _logger.LogInformation("✅ Added memory {Id} in {ElapsedMs}ms", memory.Id, stopwatch.ElapsedMilliseconds);

            return new MemoryOperationResult
            {
                Success = true,
                MemoryId = memory.Id.ToString(),
                Operation = "AddMemory",
                ExecutionTime = stopwatch.Elapsed,
                Memory = memory,
                Metadata = new Dictionary<string, object>
                {
                    ["embeddingGenerated"] = memory.Embedding.Any(),
                    ["embeddingDimensions"] = memory.Embedding.Length,
                    ["tagCount"] = memory.Tags.Count,
                    ["importance"] = memory.Importance
                }
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError("❌ Failed to add memory: {Error}", ex.Message);

            return new MemoryOperationResult
            {
                Success = false,
                Operation = "AddMemory",
                ErrorMessage = ex.Message,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<MemorySearchResponse> SearchMemoriesAsync(
        string projectPath,
        string query,
        int limit = 10,
        double threshold = 0.7,
        List<string>? tags = null,
        string tagMatchMode = "any")
    {
        try
        {
            var searchRequest = new MemorySearchRequest
            {
                Query = query,
                Limit = Math.Min(limit, 100), // Prevent excessive loads
                SimilarityThreshold = threshold,
                Tags = tags,
                TagMatchMode = tagMatchMode,
                SortBy = "relevance",
                SortOrder = "desc"
            };

            return await _semanticSearch.SearchAsync(projectPath, searchRequest);
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Memory search failed: {Error}", ex.Message);

            return new MemorySearchResponse
            {
                Query = query,
                Success = false,
                ErrorMessage = ex.Message,
                SearchTime = TimeSpan.Zero
            };
        }
    }

    public async Task<MemoryOperationResult> GetMemoryByIdAsync(string projectPath, Guid id)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var memory = await _storage.GetByIdAsync(projectPath, id);

            stopwatch.Stop();

            if (memory == null)
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "GetMemoryById",
                    ErrorMessage = $"Memory with ID {id} not found",
                    ExecutionTime = stopwatch.Elapsed
                };

            return new MemoryOperationResult
            {
                Success = true,
                MemoryId = id.ToString(),
                Operation = "GetMemoryById",
                ExecutionTime = stopwatch.Elapsed,
                Memory = memory
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError("❌ Failed to get memory {Id}: {Error}", id, ex.Message);

            return new MemoryOperationResult
            {
                Success = false,
                Operation = "GetMemoryById",
                ErrorMessage = ex.Message,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<MemoryOperationResult> UpdateMemoryAsync(
        string projectPath,
        Guid id,
        string? content = null,
        List<string>? tags = null,
        Dictionary<string, object>? metadata = null,
        int? importance = null)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var memory = await _storage.GetByIdAsync(projectPath, id);
            if (memory == null)
                return new MemoryOperationResult
                {
                    Success = false,
                    Operation = "UpdateMemory",
                    ErrorMessage = $"Memory with ID {id} not found",
                    ExecutionTime = stopwatch.Elapsed
                };

            // Update fields
            var contentChanged = false;
            if (!string.IsNullOrWhiteSpace(content) && content != memory.Content)
            {
                memory.Content = content.Trim();
                contentChanged = true;

                // Regenerate embedding if content changed
                try
                {
                    memory.Embedding = await _embeddingService.GenerateEmbeddingAsync(memory.Content);
                    _logger.LogDebug("🧠 Regenerated embedding for updated memory {Id}", id);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("⚠️ Failed to regenerate embedding: {Error}", ex.Message);
                }
            }

            if (tags != null) memory.Tags = ProcessTags(tags);

            if (metadata != null)
                foreach (var kvp in metadata)
                    memory.Metadata[kvp.Key] = kvp.Value;

            if (importance.HasValue) memory.Importance = Math.Max(0, Math.Min(10, importance.Value));

            await _storage.UpdateAsync(projectPath, memory);

            stopwatch.Stop();
            _logger.LogInformation("✅ Updated memory {Id} in {ElapsedMs}ms", id, stopwatch.ElapsedMilliseconds);

            return new MemoryOperationResult
            {
                Success = true,
                MemoryId = id.ToString(),
                Operation = "UpdateMemory",
                ExecutionTime = stopwatch.Elapsed,
                Memory = memory,
                Metadata = new Dictionary<string, object>
                {
                    ["contentChanged"] = contentChanged,
                    ["embeddingRegenerated"] = contentChanged,
                    ["tagCount"] = memory.Tags.Count,
                    ["importance"] = memory.Importance
                }
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError("❌ Failed to update memory {Id}: {Error}", id, ex.Message);

            return new MemoryOperationResult
            {
                Success = false,
                Operation = "UpdateMemory",
                ErrorMessage = ex.Message,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<MemoryOperationResult> DeleteMemoryAsync(string projectPath, Guid id)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await _storage.DeleteAsync(projectPath, id);

            stopwatch.Stop();
            _logger.LogInformation("✅ Deleted memory {Id} in {ElapsedMs}ms", id, stopwatch.ElapsedMilliseconds);

            return new MemoryOperationResult
            {
                Success = true,
                MemoryId = id.ToString(),
                Operation = "DeleteMemory",
                ExecutionTime = stopwatch.Elapsed
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError("❌ Failed to delete memory {Id}: {Error}", id, ex.Message);

            return new MemoryOperationResult
            {
                Success = false,
                Operation = "DeleteMemory",
                ErrorMessage = ex.Message,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<MemorySearchResponse> SearchByTagsAsync(string projectPath, List<string> tags, string mode = "any", int limit = 20)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("🏷️ Searching by tags: {Tags}, mode: {Mode}", string.Join(", ", tags), mode);

            var memories = (await _storage.GetByTagsAsync(projectPath, tags, mode)).ToList();

            // Apply limit
            var results = memories.Take(limit).ToList();

            stopwatch.Stop();

            _logger.LogInformation("✅ Found {Count} memories by tags in {ElapsedMs}ms", results.Count,
                stopwatch.ElapsedMilliseconds);

            return new MemorySearchResponse
            {
                Results = results,
                Query = $"tags:{string.Join(",", tags)}",
                TotalCount = memories.Count,
                SearchTime = stopwatch.Elapsed,
                Metadata = new Dictionary<string, object>
                {
                    ["tagSearch"] = true,
                    ["tags"] = tags,
                    ["mode"] = mode,
                    ["totalMemories"] = memories.Count
                }
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError("❌ Tag search failed: {Error}", ex.Message);

            return new MemorySearchResponse
            {
                Query = $"tags:{string.Join(",", tags)}",
                Success = false,
                ErrorMessage = ex.Message,
                SearchTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<MemorySearchResponse> RelatedMemoriesAsync(string projectPath, Guid id, int limit = 5)
    {
        try
        {
            return await _semanticSearch.FindRelatedAsync(projectPath, id, limit);
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Failed to find related memories for {Id}: {Error}", id, ex.Message);

            return new MemorySearchResponse
            {
                Query = $"related-to:{id}",
                Success = false,
                ErrorMessage = ex.Message,
                SearchTime = TimeSpan.Zero
            };
        }
    }

    public async Task<MemorySearchResponse> ListMemoriesAsync(
        string projectPath,
        Dictionary<string, object>? filter = null,
        string sortBy = "CreatedAt",
        string sortOrder = "desc",
        int limit = 20)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("📋 Listing memories, sort: {SortBy} {SortOrder}, limit: {Limit}", sortBy, sortOrder,
                limit);

            var allMemories = (await _storage.GetAllAsync(projectPath)).ToList();

            // Apply filters (basic implementation)
            var filtered = allMemories.AsEnumerable();

            if (filter != null)
            {
                if (filter.TryGetValue("source", out var source) && source is string sourceValue)
                    filtered = filtered.Where(m =>
                        m.Source?.Equals(sourceValue, StringComparison.OrdinalIgnoreCase) == true);

                if (filter.TryGetValue("minImportance", out var minImportance) && minImportance is int minImpValue)
                    filtered = filtered.Where(m => m.Importance >= minImpValue);
            }

            // Sort
            filtered = sortBy.ToLowerInvariant() switch
            {
                "created" => sortOrder.ToLowerInvariant() == "asc"
                    ? filtered.OrderBy(m => m.CreatedAt)
                    : filtered.OrderByDescending(m => m.CreatedAt),
                "updated" => sortOrder.ToLowerInvariant() == "asc"
                    ? filtered.OrderBy(m => m.UpdatedAt)
                    : filtered.OrderByDescending(m => m.UpdatedAt),
                "importance" => sortOrder.ToLowerInvariant() == "asc"
                    ? filtered.OrderBy(m => m.Importance)
                    : filtered.OrderByDescending(m => m.Importance),
                "accessed" => sortOrder.ToLowerInvariant() == "asc"
                    ? filtered.OrderBy(m => m.LastAccessedAt ?? DateTime.MinValue)
                    : filtered.OrderByDescending(m => m.LastAccessedAt ?? DateTime.MinValue),
                _ => sortOrder.ToLowerInvariant() == "asc"
                    ? filtered.OrderBy(m => m.CreatedAt)
                    : filtered.OrderByDescending(m => m.CreatedAt)
            };

            // Apply limit
            var results = filtered.Take(limit).ToList();

            stopwatch.Stop();

            _logger.LogInformation("✅ Listed {Count} memories in {ElapsedMs}ms", results.Count,
                stopwatch.ElapsedMilliseconds);

            return new MemorySearchResponse
            {
                Results = results,
                Query = "list-all",
                TotalCount = filtered.Count(),
                SearchTime = stopwatch.Elapsed,
                Metadata = new Dictionary<string, object>
                {
                    ["listOperation"] = true,
                    ["sortBy"] = sortBy,
                    ["sortOrder"] = sortOrder,
                    ["totalMemories"] = allMemories.Count,
                    ["filteredCount"] = filtered.Count()
                }
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError("❌ Failed to list memories: {Error}", ex.Message);

            return new MemorySearchResponse
            {
                Query = "list-all",
                Success = false,
                ErrorMessage = ex.Message,
                SearchTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<MemoryOperationResult> RebuildIndexAsync(string projectPath)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("🔄 Rebuilding memory index...");

            await _storage.RebuildIndexAsync(projectPath);

            stopwatch.Stop();
            _logger.LogInformation("✅ Index rebuilt in {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);

            return new MemoryOperationResult
            {
                Success = true,
                Operation = "RebuildIndex",
                ExecutionTime = stopwatch.Elapsed
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError("❌ Failed to rebuild index: {Error}", ex.Message);

            return new MemoryOperationResult
            {
                Success = false,
                Operation = "RebuildIndex",
                ErrorMessage = ex.Message,
                ExecutionTime = stopwatch.Elapsed
            };
        }
    }

    public async Task<Dictionary<string, object>> GetStatsAsync(string projectPath)
    {
        try
        {
            var storageStats = await _storage.GetStatsAsync(projectPath);
            var embeddingHealthy = await _embeddingService.IsHealthyAsync();
            var modelInfo = await _embeddingService.GetModelInfoAsync();

            var allMemories = (await _storage.GetAllAsync(projectPath)).ToList();

            var oldest = allMemories.Any() ? allMemories.Min(m => (DateTime?)m.CreatedAt) : null;
            var newest = allMemories.Any() ? allMemories.Max(m => (DateTime?)m.CreatedAt) : null;

            var stats = new Dictionary<string, object>(storageStats)
            {
                ["embeddingServiceHealthy"] = embeddingHealthy,
                ["modelInfo"] = modelInfo,
                ["totalMemories"] = allMemories.Count,
                ["memoriesWithEmbeddings"] = allMemories.Count(m => m.Embedding.Any()),
                ["averageImportance"] = allMemories.Any() ? allMemories.Average(m => m.Importance) : 0,
                ["totalAccesses"] = allMemories.Sum(m => m.AccessCount),
                ["oldestMemory"] = oldest ?? (object)Constants.ZeroDate,
                ["newestMemory"] = newest ?? (object)Constants.ZeroDate
            };

            return stats;
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Failed to get stats: {Error}", ex.Message);

            return new Dictionary<string, object>
            {
                ["error"] = ex.Message,
                ["embeddingServiceHealthy"] = false
            };
        }
    }

    public async Task<bool> IsHealthyAsync()
    {
        try
        {
            // Check embedding service
            var embeddingHealthy = await _embeddingService.IsHealthyAsync();
            if (!embeddingHealthy) return false;

            // Check storage by trying to get stats for a dummy project
            // This verifies storage connectivity without requiring a real project
            try
            {
                var storageStats = await _storage.GetStatsAsync("/");
                return storageStats.Count >= 0; // Just check if the call succeeds
            }
            catch
            {
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Health check failed: {Error}", ex.Message);
            return false;
        }
    }

    private List<string> ProcessTags(List<string> tags)
    {
        var processed = new List<string>();

        foreach (var tag in tags)
        {
            var cleanTag = tag.Trim().ToLowerInvariant();

            // Validate tag format (hierarchical with dots)
            if (!string.IsNullOrWhiteSpace(cleanTag) && IsValidHierarchicalTag(cleanTag))
                processed.Add(cleanTag);
            else
                _logger.LogWarning("⚠️ Invalid tag format: {Tag}", tag);
        }

        return processed.Distinct().OrderBy(t => t).ToList();
    }

    private bool IsValidHierarchicalTag(string tag)
    {
        // Allow letters, numbers, dots, hyphens, and underscores
        return tag.All(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_') &&
               !tag.StartsWith('.') && !tag.EndsWith('.') &&
               !tag.Contains(".."); // No consecutive dots
    }
}