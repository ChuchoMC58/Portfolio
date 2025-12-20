using OpenAI.Interfaces;
using OpenAI.ObjectModels.RequestModels;

namespace PortfolioApi.Services;

public class RagService : IRagService
{
    private readonly IPineconeService _pineconeService;
    private readonly IOpenAIService _openAIService;
    private readonly ILogger<RagService> _logger;

    public RagService(
        IPineconeService pineconeService,
        IOpenAIService openAIService,
        ILogger<RagService> logger)
    {
        _pineconeService = pineconeService;
        _openAIService = openAIService;
        _logger = logger;
    }

    public async Task<string> GenerateAnswerAsync(string query, int topK = 10)
    {
        _logger.LogInformation("=== RAG: Generating answer for query ===");
        _logger.LogInformation("Query: '{Query}'", query);

        // Step 1: Retrieve relevant context from Pinecone
        var matches = await _pineconeService.QueryAsync(query, topK);

        _logger.LogInformation("Retrieved {Count} matches from Pinecone", matches.Count);

        if (matches.Count == 0)
        {
            return "I don't have information about that in my knowledge base. Please ask about my skills, projects, or experience.";
        }

        // Step 2: Build context from retrieved matches (including all categories)
        var context = string.Join("\n\n", matches.Select(m =>
            $"[{m.Category.ToUpper()}] (Score: {m.Score:F4})\n{m.Content}"));

        _logger.LogInformation("Context built from {Count} matches", matches.Count);
        foreach (var match in matches)
        {
            _logger.LogInformation("  - [{Category}] Score: {Score:F4} - {Content}",
                match.Category, match.Score, match.Content);
        }

        // Step 3: Create prompt for LLM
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

        _logger.LogInformation("Sending to OpenAI for completion...");

        // Step 4: Generate answer using OpenAI
        var completionResult = await _openAIService.ChatCompletion.CreateCompletion(
            new ChatCompletionCreateRequest
            {
                Messages = new List<ChatMessage>
                {
                    ChatMessage.FromSystem(systemPrompt),
                    ChatMessage.FromUser(userPrompt)
                },
                Model = "gpt-4",
                Temperature = 0.7f,
                MaxTokens = 500
            });

        if (!completionResult.Successful)
        {
            _logger.LogError("OpenAI completion failed: {Error}", completionResult.Error?.Message);
            throw new Exception($"Failed to generate answer: {completionResult.Error?.Message}");
        }

        var answer = completionResult.Choices.FirstOrDefault()?.Message.Content
            ?? "I'm having trouble generating a response right now.";

        _logger.LogInformation("RAG answer generated successfully");
        _logger.LogInformation("Answer: {Answer}", answer);

        return answer;
    }
}
