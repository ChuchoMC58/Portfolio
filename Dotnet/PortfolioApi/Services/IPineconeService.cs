using PortfolioApi.Models;

namespace PortfolioApi.Services;

public interface IPineconeService
{
    Task UpsertAsync(PortfolioData data);
    Task UpsertBatchAsync(List<PortfolioData> dataList);
    Task<List<PortfolioMatch>> QueryAsync(string query, int topK = 3);
    Task DeleteAsync(string id);
    Task DeleteAllAsync();
}
