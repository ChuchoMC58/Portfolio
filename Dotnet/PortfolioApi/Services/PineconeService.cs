using Pinecone;
using PortfolioApi.Models;
using PineconeQueryRequest = Pinecone.QueryRequest;

namespace PortfolioApi.Services;

public class PineconeService : IPineconeService
{
    private readonly PineconeClient _pineconeClient;
    private readonly IEmbeddingService _embeddingService;
    private readonly string _indexName;

    public PineconeService(
        PineconeClient pineconeClient,
        IEmbeddingService embeddingService,
        string indexName)
    {
        _pineconeClient = pineconeClient;
        _embeddingService = embeddingService;
        _indexName = indexName;
    }

    public async Task UpsertAsync(PortfolioData data)
    {
        var embedding = await _embeddingService.GenerateEmbeddingAsync(data.Content);

        var index = _pineconeClient.Index(_indexName);

        var metadata = new Metadata
        {
            ["content"] = data.Content,
            ["category"] = data.Category
        };

        foreach (var kvp in data.Metadata)
        {
            metadata[kvp.Key] = kvp.Value;
        }

        await index.UpsertAsync(new UpsertRequest
        {
            Vectors = new[]
            {
                new Vector
                {
                    Id = data.Id,
                    Values = embedding,
                    Metadata = metadata
                }
            }
        });
    }

    public async Task UpsertBatchAsync(List<PortfolioData> dataList)
    {
        const int maxBatchSize = 100; // Conservative batch size to stay under 2MB limit
        var index = _pineconeClient.Index(_indexName);

        // Process in batches to respect Pinecone limits
        for (int i = 0; i < dataList.Count; i += maxBatchSize)
        {
            var batch = dataList.Skip(i).Take(maxBatchSize).ToList();
            var texts = batch.Select(d => d.Content).ToList();
            var embeddings = await _embeddingService.GenerateEmbeddingsAsync(texts);

            var vectors = batch.Select((data, idx) =>
            {
                var metadata = new Metadata
                {
                    ["content"] = data.Content,
                    ["category"] = data.Category
                };

                foreach (var kvp in data.Metadata)
                {
                    metadata[kvp.Key] = kvp.Value;
                }

                return new Vector
                {
                    Id = data.Id,
                    Values = embeddings[idx],
                    Metadata = metadata
                };
            }).ToArray();

            await index.UpsertAsync(new UpsertRequest
            {
                Vectors = vectors
            });
        }
    }

    public async Task<List<PortfolioMatch>> QueryAsync(string query, int topK = 3)
    {
        var embedding = await _embeddingService.GenerateEmbeddingAsync(query);

        var index = _pineconeClient.Index(_indexName);

        var queryResponse = await index.QueryAsync(new PineconeQueryRequest
        {
            Vector = embedding,
            TopK = (uint)topK,
            IncludeMetadata = true
        });

        var matches = (queryResponse.Matches ?? Array.Empty<ScoredVector>()).Select(match => new PortfolioMatch
        {
            Id = match.Id,
            Content = match.Metadata?["content"]?.ToString() ?? string.Empty,
            Category = match.Metadata?["category"]?.ToString() ?? string.Empty,
            Score = match.Score ?? 0f,
            Metadata = match.Metadata?
                .Where(kvp => kvp.Key != "content" && kvp.Key != "category")
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value?.ToString() ?? string.Empty)
                ?? new Dictionary<string, string>()
        }).ToList();

        return matches;
    }

    public async Task DeleteAsync(string id)
    {
        var index = _pineconeClient.Index(_indexName);
        await index.DeleteAsync(new DeleteRequest
        {
            Ids = new[] { id }
        });
    }

    public async Task DeleteAllAsync()
    {
        var index = _pineconeClient.Index(_indexName);
        await index.DeleteAsync(new DeleteRequest
        {
            DeleteAll = true
        });
    }
}
