using System.Text.Json;
using System.Text.Json.Serialization;
using LMCP.Core.Models.Memory;
using LMCP.Server.Configuration;

namespace LMCP.Server.Services.Storage;

/// <summary>
///     JSON file-based memory storage implementation
/// </summary>
public class JsonMemoryStorage : IMemoryStorage
{
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ILogger<JsonMemoryStorage> _logger;
    private readonly OllamaSettings _ollamaSettings;
    private readonly OptimizationSettings _optimizationSettings;
    private readonly SearchSettings _searchSettings;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private readonly StorageSettings _storageSettings;
    private DateTime _lastSaved = DateTime.UtcNow;

    private Dictionary<string, Dictionary<Guid, MemoryEntry>> _projectIndexes = new();

    public JsonMemoryStorage(
        StorageSettings storageSettings,
        OllamaSettings ollamaSettings,
        SearchSettings searchSettings,
        OptimizationSettings optimizationSettings,
        ILogger<JsonMemoryStorage> logger)
    {
        _storageSettings = storageSettings;
        _ollamaSettings = ollamaSettings;
        _searchSettings = searchSettings;
        _optimizationSettings = optimizationSettings;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
    }

    private string GetMemosDirectory(string projectPath) => Path.Combine(projectPath, _storageSettings.MemosDirectory);
    private string GetIndexPath(string projectPath) => Path.Combine(GetMemosDirectory(projectPath), _storageSettings.IndexFile);

    public async Task InitializeAsync()
    {
        await _semaphore.WaitAsync();
        try
        {
            // Initialize project indexes - loading will happen on-demand per project
            _projectIndexes = new Dictionary<string, Dictionary<Guid, MemoryEntry>>();
            _logger.LogInformation("📝 Initialized memory storage (project-specific indexes loaded on-demand)");
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task StoreAsync(string projectPath, MemoryEntry memory)
    {
        await _semaphore.WaitAsync();
        try
        {
            memory.CreatedAt = DateTime.UtcNow;
            memory.UpdatedAt = DateTime.UtcNow;

            // Get or create project-specific index
            if (!_projectIndexes.TryGetValue(projectPath, out var projectIndex))
            {
                projectIndex = new Dictionary<Guid, MemoryEntry>();
                _projectIndexes[projectPath] = projectIndex;
            }

            projectIndex[memory.Id] = memory;

            // Ensure memos directory exists for this project
            var memosDir = GetMemosDirectory(projectPath);
            if (!Directory.Exists(memosDir))
            {
                Directory.CreateDirectory(memosDir);
                _logger.LogInformation("📁 Created memos directory: {Directory}", memosDir);
            }

            // Save individual memory file
            var memoryFile = Path.Combine(memosDir, $"{memory.Id}.json");
            await File.WriteAllTextAsync(memoryFile, JsonSerializer.Serialize(memory, _jsonOptions));

            await SaveIndexAsync(projectPath);

            _logger.LogInformation("💾 Stored memory {Id} with {TagCount} tags in {ProjectPath}", memory.Id, memory.Tags.Count, projectPath);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<MemoryEntry?> GetByIdAsync(string projectPath, Guid id)
    {
        await _semaphore.WaitAsync();
        try
        {
            // Ensure project index is loaded
            if (!_projectIndexes.ContainsKey(projectPath))
                await LoadIndexAsync(projectPath);

            if (_projectIndexes[projectPath].TryGetValue(id, out var memory))
            {
                // Update access tracking if enabled
                if (_optimizationSettings.EnableAccessTracking)
                {
                    memory.AccessCount++;
                    memory.LastAccessedAt = DateTime.UtcNow;
                    await Task.Run(() => SaveIndexAsync(projectPath)); // Fire and forget for performance
                }

                return memory;
            }

            return null;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task UpdateAsync(string projectPath, MemoryEntry memory)
    {
        await _semaphore.WaitAsync();
        try
        {
            // Ensure project index is loaded
            if (!_projectIndexes.ContainsKey(projectPath))
                await LoadIndexAsync(projectPath);

            memory.UpdatedAt = DateTime.UtcNow;

            if (_projectIndexes[projectPath].ContainsKey(memory.Id))
            {
                _projectIndexes[projectPath][memory.Id] = memory;

                // Update individual memory file
                var memosDir = GetMemosDirectory(projectPath);
                var memoryFile = Path.Combine(memosDir, $"{memory.Id}.json");
                await File.WriteAllTextAsync(memoryFile, JsonSerializer.Serialize(memory, _jsonOptions));

                await SaveIndexAsync(projectPath);

                _logger.LogInformation("🔄 Updated memory {Id} in {ProjectPath}", memory.Id, projectPath);
            }
            else
            {
                _logger.LogWarning("⚠️ Memory {Id} not found for update in {ProjectPath}", memory.Id, projectPath);
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task DeleteAsync(string projectPath, Guid id)
    {
        await _semaphore.WaitAsync();
        try
        {
            // Ensure project index is loaded
            if (!_projectIndexes.ContainsKey(projectPath))
                await LoadIndexAsync(projectPath);

            if (_projectIndexes[projectPath].Remove(id))
            {
                // Delete individual memory file
                var memosDir = GetMemosDirectory(projectPath);
                var memoryFile = Path.Combine(memosDir, $"{id}.json");
                if (File.Exists(memoryFile)) File.Delete(memoryFile);

                await SaveIndexAsync(projectPath);

                _logger.LogInformation("🗑️ Deleted memory {Id} from {ProjectPath}", id, projectPath);
            }
            else
            {
                _logger.LogWarning("⚠️ Memory {Id} not found for deletion in {ProjectPath}", id, projectPath);
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<IEnumerable<MemoryEntry>> GetAllAsync(string projectPath)
    {
        await _semaphore.WaitAsync();
        try
        {
            // Ensure project index is loaded
            if (!_projectIndexes.ContainsKey(projectPath))
                await LoadIndexAsync(projectPath);

            return _projectIndexes[projectPath].Values.ToList();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<IEnumerable<MemoryEntry>> GetByTagsAsync(string projectPath, List<string> tags, string matchMode = "any")
    {
        await _semaphore.WaitAsync();
        try
        {
            // Ensure project index is loaded
            if (!_projectIndexes.ContainsKey(projectPath))
                await LoadIndexAsync(projectPath);

            var results = new List<MemoryEntry>();

            foreach (var memory in _projectIndexes[projectPath].Values)
            {
                var matches = matchMode.ToLower() switch
                {
                    "all" => tags.All(tag => memory.Tags.Any(mt => TagHierarchy.Parse(mt).Matches(tag))),
                    "any" => tags.Any(tag => memory.Tags.Any(mt => TagHierarchy.Parse(mt).Matches(tag))),
                    _ => tags.Any(tag => memory.Tags.Any(mt => TagHierarchy.Parse(mt).Matches(tag)))
                };

                if (matches) results.Add(memory);
            }

            return results;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<IEnumerable<MemoryEntry>> GetByContentAsync(string projectPath, string content)
    {
        await _semaphore.WaitAsync();
        try
        {
            // Ensure project index is loaded
            if (!_projectIndexes.ContainsKey(projectPath))
                await LoadIndexAsync(projectPath);

            return _projectIndexes[projectPath].Values
                .Where(m => m.Content.Contains(content, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<IEnumerable<MemoryEntry>> GetAllWithEmbeddingsAsync(string projectPath)
    {
        await _semaphore.WaitAsync();
        try
        {
            // Ensure project index is loaded
            if (!_projectIndexes.ContainsKey(projectPath))
                await LoadIndexAsync(projectPath);

            var allMemories = _projectIndexes[projectPath].Values.ToList();
            var memoriesWithEmbeddings = allMemories.Where(m => m.Embedding != null && m.Embedding.Any()).ToList();

            _logger.LogDebug("📊 GetAllWithEmbeddingsAsync for {ProjectPath}: {Total} total memories, {WithEmbeddings} with embeddings",
                projectPath, allMemories.Count, memoriesWithEmbeddings.Count);

            return memoriesWithEmbeddings;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task RebuildIndexAsync(string projectPath)
    {
        await _semaphore.WaitAsync();
        try
        {
            _logger.LogInformation("🔄 Rebuilding memory index from files for {ProjectPath}...", projectPath);

            // Initialize or clear project index
            _projectIndexes[projectPath] = new Dictionary<Guid, MemoryEntry>();

            // Load all memory files for this project
            var memosDir = GetMemosDirectory(projectPath);
            if (!Directory.Exists(memosDir))
            {
                _logger.LogInformation("📁 Memos directory doesn't exist for {ProjectPath}, creating empty index", projectPath);
                await SaveIndexAsync(projectPath);
                return;
            }

            var memoryFiles = Directory.GetFiles(memosDir, "*.json")
                .Where(f => !Path.GetFileName(f)
                    .Equals(_storageSettings.IndexFile, StringComparison.OrdinalIgnoreCase));

            foreach (var file in memoryFiles)
                try
                {
                    var json = await File.ReadAllTextAsync(file);
                    var memory = JsonSerializer.Deserialize<MemoryEntry>(json, _jsonOptions);
                    if (memory != null) _projectIndexes[projectPath][memory.Id] = memory;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("⚠️ Failed to load memory file {File}: {Error}", file, ex.Message);
                }

            await SaveIndexAsync(projectPath);

            _logger.LogInformation("✅ Rebuilt index for {ProjectPath} with {Count} memory entries", projectPath, _projectIndexes[projectPath].Count);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<Dictionary<string, object>> GetStatsAsync(string projectPath)
    {
        await _semaphore.WaitAsync();
        try
        {
            // Ensure project index is loaded
            if (!_projectIndexes.ContainsKey(projectPath))
                await LoadIndexAsync(projectPath);

            var projectIndex = _projectIndexes[projectPath];
            var stats = new Dictionary<string, object>
            {
                ["ProjectPath"] = projectPath,
                ["TotalMemories"] = projectIndex.Count,
                ["MemoriesWithEmbeddings"] = projectIndex.Values.Count(m => m.Embedding != null && m.Embedding.Any()),
                ["TotalTags"] = projectIndex.Values.SelectMany(m => m.Tags).Distinct().Count(),
                ["LastSaved"] = _lastSaved,
                ["IndexPath"] = GetIndexPath(projectPath),
                ["MemosDirectory"] = GetMemosDirectory(projectPath)
            };

            // Tag frequency
            var tagFrequency = projectIndex.Values
                .SelectMany(m => m.Tags)
                .GroupBy(tag => tag)
                .ToDictionary(g => g.Key, g => g.Count());

            stats["TagFrequency"] = tagFrequency;

            // Storage size
            var memosDir = GetMemosDirectory(projectPath);
            if (Directory.Exists(memosDir))
            {
                var files = Directory.GetFiles(memosDir, "*.json");
                var totalSize = files.Sum(f => new FileInfo(f).Length);
                stats["StorageSizeBytes"] = totalSize;
                stats["StorageSizeMB"] = Math.Round(totalSize / (1024.0 * 1024.0), 2);
            }

            return stats;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task LoadIndexAsync(string projectPath)
    {
        try
        {
            var indexPath = GetIndexPath(projectPath);
            if (File.Exists(indexPath))
            {
                var json = await File.ReadAllTextAsync(indexPath);
                var index = JsonSerializer.Deserialize<Dictionary<Guid, MemoryEntry>>(json, _jsonOptions);
                if (index != null)
                {
                    _projectIndexes[projectPath] = index;
                    _logger.LogInformation("📚 Loaded {Count} memory entries from index for {ProjectPath}", index.Count, projectPath);
                }
            }
            else
            {
                _projectIndexes[projectPath] = new Dictionary<Guid, MemoryEntry>();
                _logger.LogInformation("📝 Created new memory index for {ProjectPath}", projectPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Failed to load memory index for {ProjectPath}: {Error}", projectPath, ex.Message);
            _projectIndexes[projectPath] = new Dictionary<Guid, MemoryEntry>(); // Initialize empty on error
        }
    }

    private async Task SaveIndexAsync(string projectPath)
    {
        try
        {
            if (_projectIndexes.TryGetValue(projectPath, out var projectIndex))
            {
                var json = JsonSerializer.Serialize(projectIndex, _jsonOptions);
                var indexPath = GetIndexPath(projectPath);
                await File.WriteAllTextAsync(indexPath, json);
                _lastSaved = DateTime.UtcNow;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Failed to save memory index for {ProjectPath}: {Error}", projectPath, ex.Message);
            throw;
        }
    }

    private async Task SaveIndexAsync()
    {
        // Legacy method for backward compatibility - saves to default location
        await SaveIndexAsync(Directory.GetCurrentDirectory());
    }
}