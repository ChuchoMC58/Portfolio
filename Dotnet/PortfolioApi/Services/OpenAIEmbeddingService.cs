using OpenAI.Interfaces;
using OpenAI.ObjectModels.RequestModels;

namespace PortfolioApi.Services;

public class OpenAIEmbeddingService : IEmbeddingService
{
    private readonly IOpenAIService _openAIService;
    private readonly ILogger<OpenAIEmbeddingService> _logger;
    private const string EmbeddingModel = "text-embedding-3-small";

    public OpenAIEmbeddingService(IOpenAIService openAIService, ILogger<OpenAIEmbeddingService> logger)
    {
        _openAIService = openAIService;
        _logger = logger;
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text)
    {
        _logger.LogInformation("Generating embedding for text: '{Text}'", text);

        var embeddingResult = await _openAIService.Embeddings.CreateEmbedding(
            new EmbeddingCreateRequest
            {
                InputAsList = new List<string> { text },
                Model = EmbeddingModel
            });

        if (!embeddingResult.Successful)
        {
            throw new Exception($"Failed to generate embedding: {embeddingResult.Error?.Message}");
        }

        var embedding = embeddingResult.Data.FirstOrDefault()?.Embedding.ToArray()
            ?? throw new Exception("No embedding data returned");

        _logger.LogInformation("Generated embedding with {Dimensions} dimensions", embedding.Length);

        return embedding.Select(d => (float)d).ToArray();
    }

    public async Task<List<float[]>> GenerateEmbeddingsAsync(List<string> texts)
    {
        var embeddingResult = await _openAIService.Embeddings.CreateEmbedding(
            new EmbeddingCreateRequest
            {
                InputAsList = texts,
                Model = EmbeddingModel
            });

        if (!embeddingResult.Successful)
        {
            throw new Exception($"Failed to generate embeddings: {embeddingResult.Error?.Message}");
        }

        return embeddingResult.Data
            .Select(d => d.Embedding.Select(v => (float)v).ToArray())
            .ToList();
    }
}
