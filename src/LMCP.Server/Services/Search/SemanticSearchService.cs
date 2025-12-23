using System.Diagnostics;
using LMCP.Core.Models.Memory;
using LMCP.Server.Configuration;
using LMCP.Server.Services.AI;
using LMCP.Server.Services.Storage;

namespace LMCP.Server.Services.Search;

/// <summary>
///     Semantic search service with hierarchical tag support and vector similarity
/// </summary>
public class SemanticSearchService : ISemanticSearchService
{
    private readonly IEmbeddingService _embeddingService;
    private readonly ILogger<SemanticSearchService> _logger;
    private readonly SearchSettings _settings;
    private readonly IMemoryStorage _storage;

    public SemanticSearchService(
        IMemoryStorage storage,
        IEmbeddingService embeddingService,
        SearchSettings searchSettings,
        ILogger<SemanticSearchService> logger)
    {
        _storage = storage;
        _embeddingService = embeddingService;
        _settings = searchSettings;
        _logger = logger;
    }

    public async Task<MemorySearchResponse> SearchAsync(string projectPath, MemorySearchRequest request)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("🔍 Searching memories with query: {Query}, Limit: {Limit}",
                request.Query, request.Limit);

            // Step 1: Generate embedding for the query
            var queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(request.Query);
            _logger.LogDebug("🧠 Generated query embedding with {Dimensions} dimensions", queryEmbedding.Length);

            // Step 2: Get all memories with embeddings for this project
            var allMemories = (await _storage.GetAllWithEmbeddingsAsync(projectPath)).ToList();
            _logger.LogDebug("📊 Found {Count} memories with embeddings", allMemories.Count);

            if (!allMemories.Any())
            {
                _logger.LogWarning("⚠️ No memories with embeddings found");
                return new MemorySearchResponse
                {
                    Query = request.Query,
                    TotalCount = 0,
                    SearchTime = stopwatch.Elapsed,
                    Metadata = new Dictionary<string, object>
                    {
                        ["queryEmbeddingDimensions"] = queryEmbedding.Length,
                        ["totalMemories"] = 0,
                        ["memoriesWithEmbeddings"] = 0
                    }
                };
            }

            // Step 3: Calculate similarities
            var similarityResults = await CalculateSimilaritiesAsync(projectPath, queryEmbedding, allMemories);
            _logger.LogDebug("🔢 Calculated similarities for {Count} memories", similarityResults.Count);

            if (similarityResults.Any())
            {
                var topSimilarity = similarityResults.Max(r => r.Similarity);
                var avgSimilarity = similarityResults.Average(r => r.Similarity);
                _logger.LogDebug("📊 Similarity stats: max={Max:F4}, avg={Avg:F4}, threshold={Threshold}",
                    topSimilarity, avgSimilarity, request.SimilarityThreshold);
            }

            // Step 4: Apply filters
            var filteredResults = ApplyFilters(similarityResults, request);
            _logger.LogDebug("🎯 After filtering: {Count} results remain", filteredResults.Count);

            // Step 5: Sort results
            var sortedResults = SortResults(filteredResults, request);

            // Step 6: Take top results
            var finalResults = sortedResults
                .Take(request.Limit)
                .Select(r => r.Memory)
                .ToList();

            stopwatch.Stop();

            _logger.LogInformation("✅ Found {Count} results in {ElapsedMs}ms",
                finalResults.Count, stopwatch.ElapsedMilliseconds);

            return new MemorySearchResponse
            {
                Results = finalResults,
                Query = request.Query,
                TotalCount = filteredResults.Count,
                SearchTime = stopwatch.Elapsed,
                Metadata = new Dictionary<string, object>
                {
                    ["queryEmbeddingDimensions"] = queryEmbedding.Length,
                    ["totalMemories"] = allMemories.Count,
                    ["filteredCount"] = filteredResults.Count,
                    ["similaritiesCalculated"] = similarityResults.Count,
                    ["threshold"] = request.SimilarityThreshold,
                    ["tagFilters"] = request.Tags?.ToList() ?? new List<string>(),
                    ["tagMatchMode"] = request.TagMatchMode
                }
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError("❌ Search failed: {Error}", ex.Message);

            return new MemorySearchResponse
            {
                Query = request.Query,
                Success = false,
                ErrorMessage = ex.Message,
                SearchTime = stopwatch.Elapsed,
                Metadata = new Dictionary<string, object>
                {
                    ["error"] = ex.Message,
                    ["queryEmbeddingDimensions"] = 0
                }
            };
        }
    }

    public async Task<MemorySearchResponse> FindRelatedAsync(string projectPath, Guid referenceId, int limit = 5)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("🔗 Finding related memories for reference: {ReferenceId}", referenceId);

            // Step 1: Get reference memory
            var referenceMemory = await _storage.GetByIdAsync(projectPath, referenceId);
            if (referenceMemory == null || !referenceMemory.Embedding.Any())
                throw new InvalidOperationException($"Reference memory {referenceId} not found or has no embedding");

            // Step 2: Get all other memories with embeddings
            var allMemories = (await _storage.GetAllWithEmbeddingsAsync(projectPath))
                .Where(m => m.Id != referenceId)
                .ToList();

            if (!allMemories.Any())
                return new MemorySearchResponse
                {
                    Query = $"related-to:{referenceId}",
                    TotalCount = 0,
                    SearchTime = stopwatch.Elapsed,
                    Metadata = new Dictionary<string, object>
                    {
                        ["referenceId"] = referenceId,
                        ["totalMemories"] = 0
                    }
                };

            // Step 3: Calculate similarities
            var similarityResults = await CalculateSimilaritiesAsync(projectPath, referenceMemory.Embedding, allMemories);

            // Step 4: Sort by similarity (descending) and take top results
            var relatedMemories = similarityResults
                .OrderByDescending(r => r.Similarity)
                .Take(limit)
                .Select(r => r.Memory)
                .ToList();

            // Assign similarity scores for display
            for (var i = 0; i < relatedMemories.Count; i++)
                relatedMemories[i].RelevanceScore = similarityResults[i].Similarity;

            stopwatch.Stop();

            _logger.LogInformation("✅ Found {Count} related memories in {ElapsedMs}ms",
                relatedMemories.Count, stopwatch.ElapsedMilliseconds);

            return new MemorySearchResponse
            {
                Results = relatedMemories,
                Query = $"related-to:{referenceId}",
                TotalCount = similarityResults.Count,
                SearchTime = stopwatch.Elapsed,
                Metadata = new Dictionary<string, object>
                {
                    ["referenceId"] = referenceId,
                    ["referenceContent"] = referenceMemory.Content[..Math.Min(100, referenceMemory.Content.Length)],
                    ["totalMemories"] = allMemories.Count,
                    ["averageSimilarity"] = similarityResults.Average(r => r.Similarity)
                }
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError("❌ Failed to find related memories: {Error}", ex.Message);

            return new MemorySearchResponse
            {
                Query = $"related-to:{referenceId}",
                Success = false,
                ErrorMessage = ex.Message,
                SearchTime = stopwatch.Elapsed,
                Metadata = new Dictionary<string, object>
                {
                    ["referenceId"] = referenceId,
                    ["error"] = ex.Message
                }
            };
        }
    }

    public double CalculateSimilarity(float[] embedding1, float[] embedding2)
    {
        if (embedding1.Length != embedding2.Length)
            throw new ArgumentException($"Embedding dimensions must match: {embedding1.Length} vs {embedding2.Length}");

        // Calculate cosine similarity
        var dotProduct = 0.0;
        var magnitude1 = 0.0;
        var magnitude2 = 0.0;

        for (var i = 0; i < embedding1.Length; i++)
        {
            dotProduct += embedding1[i] * embedding2[i];
            magnitude1 += embedding1[i] * embedding1[i];
            magnitude2 += embedding2[i] * embedding2[i];
        }

        magnitude1 = Math.Sqrt(magnitude1);
        magnitude2 = Math.Sqrt(magnitude2);

        if (magnitude1 == 0 || magnitude2 == 0) return 0.0;

        return dotProduct / (magnitude1 * magnitude2);
    }

    public async Task<List<(MemoryEntry Memory, double Similarity)>> CalculateSimilaritiesAsync(
        string projectPath,
        float[] queryEmbedding,
        IEnumerable<MemoryEntry> memories)
    {
        var results = new List<(MemoryEntry Memory, double Similarity)>();

        await Task.Run(() =>
        {
            foreach (var memory in memories)
            {
                if (!memory.Embedding.Any()) continue;

                var similarity = CalculateSimilarity(queryEmbedding, memory.Embedding);
                memory.RelevanceScore = similarity;
                results.Add((memory, similarity));
            }
        });

        return results;
    }

    private List<(MemoryEntry Memory, double Similarity)> ApplyFilters(
        List<(MemoryEntry Memory, double Similarity)> similarityResults,
        MemorySearchRequest request)
    {
        var filtered = similarityResults.Where(r =>
        {
            // Similarity threshold
            if (r.Similarity < request.SimilarityThreshold) return false;

            // Tag filters
            if (request.Tags?.Any() == true)
            {
                var tagMatches = request.TagMatchMode.ToLowerInvariant() switch
                {
                    "all" => request.Tags.All(tag =>
                        r.Memory.Tags.Any(mt => TagHierarchy.Parse(mt).Matches(tag))),
                    "any" => request.Tags.Any(tag =>
                        r.Memory.Tags.Any(mt => TagHierarchy.Parse(mt).Matches(tag))),
                    _ => false
                };

                if (!tagMatches) return false;
            }

            // Source filter
            if (!string.IsNullOrEmpty(request.Source) &&
                r.Memory.Source?.Equals(request.Source, StringComparison.OrdinalIgnoreCase) != true)
                return false;

            // Importance filter
            if (request.MinImportance.HasValue && r.Memory.Importance < request.MinImportance.Value) return false;

            // Date filters
            if (request.CreatedAfter.HasValue && r.Memory.CreatedAt < request.CreatedAfter.Value) return false;

            if (request.CreatedBefore.HasValue && r.Memory.CreatedAt > request.CreatedBefore.Value) return false;

            return true;
        }).ToList();

        _logger.LogDebug("🔍 Applied filters: {Total} -> {Filtered}",
            similarityResults.Count, filtered.Count);

        return filtered;
    }

    private List<(MemoryEntry Memory, double Similarity)> SortResults(
        List<(MemoryEntry Memory, double Similarity)> results,
        MemorySearchRequest request)
    {
        var sorted = request.SortBy.ToLowerInvariant() switch
        {
            "relevance" => request.SortOrder.ToLowerInvariant() == "asc"
                ? results.OrderBy(r => r.Similarity).ToList()
                : results.OrderByDescending(r => r.Similarity).ToList(),

            "created" => request.SortOrder.ToLowerInvariant() == "asc"
                ? results.OrderBy(r => r.Memory.CreatedAt).ToList()
                : results.OrderByDescending(r => r.Memory.CreatedAt).ToList(),

            "updated" => request.SortOrder.ToLowerInvariant() == "asc"
                ? results.OrderBy(r => r.Memory.UpdatedAt).ToList()
                : results.OrderByDescending(r => r.Memory.UpdatedAt).ToList(),

            "accessed" => request.SortOrder.ToLowerInvariant() == "asc"
                ? results.OrderBy(r => r.Memory.LastAccessedAt ?? DateTime.MinValue).ToList()
                : results.OrderByDescending(r => r.Memory.LastAccessedAt ?? DateTime.MinValue).ToList(),

            "importance" => request.SortOrder.ToLowerInvariant() == "asc"
                ? results.OrderBy(r => r.Memory.Importance).ToList()
                : results.OrderByDescending(r => r.Memory.Importance).ToList(),

            _ => results.OrderByDescending(r => r.Similarity).ToList() // Default to relevance
        };

        return sorted;
    }
}