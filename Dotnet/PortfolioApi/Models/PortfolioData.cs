namespace PortfolioApi.Models;

public class PortfolioData
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Content { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty; // "skill", "project", "bio", "faq", etc.
    public Dictionary<string, string> Metadata { get; set; } = new();
}

public class QueryRequest
{
    public string Query { get; set; } = string.Empty;
    public int TopK { get; set; } = 3;
}

public class QueryResponse
{
    public string Answer { get; set; } = string.Empty;
    public List<PortfolioMatch> Matches { get; set; } = new();
}

public class PortfolioMatch
{
    public string Id { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public float Score { get; set; }
    public Dictionary<string, string> Metadata { get; set; } = new();
}
