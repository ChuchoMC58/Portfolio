namespace PortfolioApi.Services;

public interface IRagService
{
    Task<string> GenerateAnswerAsync(string query, int topK = 10);
}
