using Microsoft.AspNetCore.Mvc;
using PortfolioApi.Models;
using PortfolioApi.Services;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class KnowledgeController : ControllerBase
{
    private readonly IPineconeService _pineconeService;
    private readonly IRagService _ragService;
    private readonly ILogger<KnowledgeController> _logger;

    public KnowledgeController(
        IPineconeService pineconeService,
        IRagService ragService,
        ILogger<KnowledgeController> logger)
    {
        _pineconeService = pineconeService;
        _ragService = ragService;
        _logger = logger;
    }

    [HttpPost("upsert")]
    public async Task<IActionResult> UpsertData([FromBody] PortfolioData data)
    {
        try
        {
            await _pineconeService.UpsertAsync(data);
            return Ok(new { message = "Data upserted successfully", id = data.Id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error upserting data");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpPost("upsert-batch")]
    public async Task<IActionResult> UpsertBatch([FromBody] List<PortfolioData> dataList)
    {
        try
        {
            await _pineconeService.UpsertBatchAsync(dataList);
            return Ok(new { message = "Batch upserted successfully", count = dataList.Count });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error upserting batch");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpPost("query")]
    public async Task<IActionResult> Query([FromBody] QueryRequest request)
    {
        try
        {
            _logger.LogInformation("=== QUERY RECEIVED ===");
            _logger.LogInformation("Query: '{Query}'", request.Query);
            _logger.LogInformation("TopK: {TopK}", request.TopK);

            // Use RAG to generate answer
            var answer = await _ragService.GenerateAnswerAsync(request.Query, request.TopK);

            return Ok(new QueryResponse { Answer = answer });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying knowledge base");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpDelete("delete-all")]
    public async Task<IActionResult> DeleteAll()
    {
        try
        {
            await _pineconeService.DeleteAllAsync();
            return Ok(new { message = "All data deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting all data");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        try
        {
            await _pineconeService.DeleteAsync(id);
            return Ok(new { message = "Data deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting data");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}
