using System.Diagnostics;
using System.Text;
using System.Text.Json;
using LMCP.Server.Configuration;
using Microsoft.Extensions.AI;
using OllamaSharp;

namespace LMCP.Server.Services.AI;

/// <summary>
///     Ollama-based embedding service using OllamaSharp for API access
/// </summary>
public class OllamaEmbeddingService : IEmbeddingService
{
    private readonly ILogger<OllamaEmbeddingService> _logger;
    private readonly OllamaSettings _settings;
    private readonly HttpClient _httpClient;
    private IOllamaApiClient? _client;

    public OllamaEmbeddingService(OllamaSettings settings, ILogger<OllamaEmbeddingService> logger)
        : this(settings, logger, new HttpClient())
    {
    }

    public OllamaEmbeddingService(OllamaSettings settings, ILogger<OllamaEmbeddingService> logger, HttpClient httpClient)
    {
        _settings = settings;
        _logger = logger;
        _httpClient = httpClient;

        InitializeClient();
    }

    /// <summary>
    ///     Generate embedding using direct Ollama API call
    /// </summary>
    private async Task<float[]> GenerateEmbeddingDirectAsync(string text)
    {
        var requestPayload = new
        {
            model = _settings.EmbeddingModel,
            input = text
        };

        var json = JsonSerializer.Serialize(requestPayload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync($"{_settings.Endpoint}/api/embed", content);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(responseJson);
        var embeddings = doc.RootElement.GetProperty("embeddings");
        var embeddingArray = embeddings.EnumerateArray().First();

        return embeddingArray.EnumerateArray().Select(x => x.GetSingle()).ToArray();
    }

    /// <summary>
    ///     Get list of models using direct Ollama API call
    /// </summary>
    private async Task<List<object>> GetModelsDirectAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync($"{_settings.Endpoint}/api/tags");
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseJson);
            var models = doc.RootElement.GetProperty("models");

            return models.EnumerateArray().Select(x =>
            {
                var modelObj = new Dictionary<string, object>();
                modelObj["name"] = x.GetProperty("name").GetString() ?? "";
                modelObj["size"] = x.GetProperty("size").GetInt64();
                modelObj["digest"] = x.GetProperty("digest").GetString() ?? "";
                modelObj["modified_at"] = x.GetProperty("modified_at").GetDateTime();
                return (object)modelObj;
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogDebug("⚠️ Could not fetch model list: {Error}", ex.Message);
            return new List<object>();
        }
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text)
    {
        var correlationId = Guid.NewGuid().ToString("N").Substring(0, 8);
        _logger.LogInformation("[{CorrelationId}] 🔍 Starting embedding generation for text length: {Length}", correlationId, text.Length);

        if (_client == null) throw new InvalidOperationException("Ollama client not initialized");

        try
        {
            var stopwatch = Stopwatch.StartNew();

            _logger.LogDebug("[{CorrelationId}] 📡 Calling Ollama API: POST /api/embed", correlationId);

            // Generate embedding using direct API call
            var embedding = await GenerateEmbeddingDirectAsync(text);

            stopwatch.Stop();
            _logger.LogInformation("[{CorrelationId}] ✅ Embedding generated successfully in {ElapsedMs}ms, dimensions: {Dimensions}",
                correlationId, stopwatch.ElapsedMilliseconds, embedding.Length);

            // Log first few embedding values for debugging
            _logger.LogDebug("[{CorrelationId}] 📊 Sample embedding values: [{Values}]",
                correlationId, string.Join(", ", embedding.Take(5).Select(x => x.ToString("F4"))));

            // Verify embedding dimensions
            if (embedding.Length != _settings.Dimensions)
                _logger.LogWarning("[{CorrelationId}] ⚠️ Embedding dimension mismatch: expected {Expected}, got {Actual}",
                    correlationId, _settings.Dimensions, embedding.Length);

            return embedding;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[{CorrelationId}] ❌ Embedding generation failed", correlationId);
            throw;
        }
    }

    public async Task<List<float[]>> GenerateEmbeddingsAsync(IEnumerable<string> texts)
    {
        if (_client == null) throw new InvalidOperationException("Ollama client not initialized");

        try
        {
            var textList = texts.ToList();
            _logger.LogInformation("🔍 Generating {Count} embeddings in batch", textList.Count);

            var stopwatch = Stopwatch.StartNew();

            var embeddings = new List<float[]>();

            // Process embeddings one by one for simplicity
            for (var i = 0; i < textList.Count; i++)
            {
                var embedding = await GenerateEmbeddingAsync(textList[i]);
                embeddings.Add(embedding);

                // Small delay between requests to avoid overwhelming Ollama
                if (i < textList.Count - 1) await Task.Delay(50);
            }

            stopwatch.Stop();
            _logger.LogInformation("✅ Generated {Count} embeddings in {ElapsedMs}ms",
                embeddings.Count, stopwatch.ElapsedMilliseconds);

            return embeddings;
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Failed to generate embeddings batch: {Error}", ex.Message);
            throw;
        }
    }

    public async Task<bool> IsHealthyAsync()
    {
        try
        {
            if (_client == null) return false;

            // Test with a simple embedding request
            var testEmbedding = await GenerateEmbeddingDirectAsync("test");
            return testEmbedding.Length > 0;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("⚠️ Health check failed: {Error}", ex.Message);
            return false;
        }
    }

    public async Task<Dictionary<string, object>> GetModelInfoAsync()
    {
        try
        {
            var info = new Dictionary<string, object>
            {
                ["model"] = _settings.EmbeddingModel,
                ["dimensions"] = _settings.Dimensions,
                ["endpoint"] = _settings.Endpoint,
                ["timeout"] = _settings.Timeout,
                ["healthy"] = await IsHealthyAsync()
            };

            // Try to get list of available models from Ollama
            try
            {
                var client = new OllamaApiClient(new Uri(_settings.Endpoint));
                var models = await client.ListLocalModelsAsync();
                if (models?.Any() == true)
                {
                    info["availableModels"] = models.Select(m => m.Name ?? "").ToList();

                    // Find current model details
                    var currentModel = models.FirstOrDefault(m =>
                        m.Name?.Contains(_settings.EmbeddingModel) == true);

                    if (currentModel != null)
                    {
                        info["modelSize"] = currentModel.Size;
                        info["modelDigest"] = currentModel.Digest ?? "";
                        info["modelModified"] = currentModel.ModifiedAt;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug("⚠️ Could not fetch model list: {Error}", ex.Message);
            }

            return info;
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Failed to get model info: {Error}", ex.Message);

            return new Dictionary<string, object>
            {
                ["error"] = ex.Message,
                ["healthy"] = false
            };
        }
    }

    private void InitializeClient()
    {
        try
        {
            var uri = new Uri(_settings.Endpoint);
            _client = new OllamaApiClient(uri);

            _logger.LogInformation("🧠 Initialized Ollama embedding service with endpoint: {Endpoint}, model: {Model}",
                _settings.Endpoint, _settings.Endpoint);
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Failed to initialize Ollama client: {Error}", ex.Message);
            throw;
        }
    }
}