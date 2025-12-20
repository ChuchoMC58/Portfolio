using LangChain.Providers.OpenAI;
using static LangChain.Chains.Chain;

namespace PortfolioApi.Services;

public class LangChainRagService : IRagService
{
    private readonly IPineconeService _pineconeService;
    private readonly ILogger<LangChainRagService> _logger;
    private readonly string _apiKey;

    public LangChainRagService(
        IPineconeService pineconeService,
        IConfiguration configuration,
        ILogger<LangChainRagService> logger)
    {
        _pineconeService = pineconeService;
        _logger = logger;
        _apiKey = configuration["OpenAI:ApiKey"]
            ?? throw new InvalidOperationException("OpenAI API key not configured");
    }

    public async Task<string> GenerateAnswerAsync(string query, int topK = 10)
    {
        _logger.LogInformation("=== LANGCHAIN RAG: Generating answer for query ===");
        _logger.LogInformation("Query: '{Query}'", query);

        // Step 1: Retrieve relevant context from Pinecone
        var matches = await _pineconeService.QueryAsync(query, topK);

        _logger.LogInformation("Retrieved {Count} matches from Pinecone", matches.Count);

        if (matches.Count == 0)
        {
            return "I don't have information about that in my knowledge base. Please ask about my skills, projects, or experience.";
        }

        // Step 2: Build context from retrieved matches
        var context = string.Join("\n\n", matches.Select(m =>
            $"[{m.Category.ToUpper()}] (Score: {m.Score:F4})\n{m.Content}"));

        _logger.LogInformation("Context built from {Count} matches", matches.Count);
        foreach (var match in matches)
        {
            _logger.LogInformation("  - [{Category}] Score: {Score:F4} - {Content}",
                match.Category, match.Score, match.Content);
        }

        // Step 3: Create LangChain OpenAI chat model
        var provider = new OpenAiProvider(_apiKey);
        var model = new OpenAiChatModel(provider, id: "gpt-4");

        // Step 4: Create system and user messages
        var systemPrompt = @"You are an AI assistant for Santos de Jesus Mateo Camacho's portfolio.
This is both a personal portfolio showcasing his skills, experience, and projects, AND a live demonstration
of effective AI application techniques including RAG (Retrieval-Augmented Generation), vector embeddings,
semantic search with Pinecone, and voice interfaces.

The portfolio demonstrates practical implementation of AI technologies while presenting information about:
- Technical skills and expertise
- Projects and work experience
- Professional background
- How to get in touch

Guidelines:
- Answer questions naturally and conversationally as if representing Santos
- Use first person (I, my, me) when discussing his work and experience
- Be concise but informative
- When relevant, you can mention that this portfolio itself demonstrates the AI techniques being discussed
- If the context doesn't contain relevant information, politely say so
- Focus on the most relevant information from the context
- Don't make up information not present in the context";

        var userPrompt = $@"Context from knowledge base:
{context}

Question: {query}

Please provide a natural, helpful answer based on the context above.";

        _logger.LogInformation("Sending to OpenAI via LangChain...");

        // Step 5: Generate answer using LangChain
        var fullPrompt = $"{systemPrompt}\n\n{userPrompt}";
        var result = "";

        await foreach (var response in model.GenerateAsync(fullPrompt))
        {
            var lastMessage = response.Messages.LastOrDefault();
            result = lastMessage.Content ?? "";
        }

        if (string.IsNullOrWhiteSpace(result))
        {
            result = "I'm having trouble generating a response right now.";
        }

        _logger.LogInformation("LangChain RAG answer generated successfully");
        _logger.LogInformation("Answer: {Answer}", result);

        return result.Trim();
    }
}
