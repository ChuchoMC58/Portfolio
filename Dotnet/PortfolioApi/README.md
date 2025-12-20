# Portfolio API - Pinecone Knowledge Base

This .NET Web API integrates with Pinecone vector database to store and retrieve portfolio information using semantic search.

## Prerequisites

1. **Pinecone Account**: Sign up at https://www.pinecone.io/
2. **OpenAI Account**: Get API key from https://platform.openai.com/api-keys
3. **.NET 10 SDK**: Already installed on your system

## Setup Instructions

### 1. Create Pinecone Index

**Option A: Using Pinecone Console (Recommended for beginners)**
1. Log in to Pinecone Console
2. Click "Create Index"
3. Configure the index:
   - **Name**: `portfolio-knowledge`
   - **Dimensions**: `1536` (for text-embedding-3-small model)
   - **Metric**: `cosine`
   - **Plan**: Starter (free)

**Option B: Using Pinecone CLI (For advanced users)**
```bash
# Install Pinecone CLI
pip install pinecone

# Create index (you can use integrated embeddings to skip OpenAI)
pc index create -n portfolio-knowledge -m cosine -c serverless -r us-east-1 --dimension 1536
```

### 2. Configure API Keys

Update `appsettings.json` with your credentials:

```json
{
  "Pinecone": {
    "ApiKey": "YOUR_PINECONE_API_KEY",
    "Environment": "YOUR_PINECONE_ENVIRONMENT",
    "IndexName": "portfolio-knowledge"
  },
  "OpenAI": {
    "ApiKey": "YOUR_OPENAI_API_KEY"
  }
}
```

**To find your Pinecone environment:**
- In Pinecone Console, go to "API Keys"
- Look for the environment (e.g., "us-east-1-aws")

### 3. Run the API

```bash
cd C:\Users\cetso\Documents\Portfolio\Dotnet\PortfolioApi
dotnet run
```

The API will start on `https://localhost:7001`

### 4. Seed the Knowledge Base

Use a tool like Postman or cURL to upload the seed data:

```bash
curl -X POST https://localhost:7001/api/knowledge/upsert-batch \
  -H "Content-Type: application/json" \
  -d @Data/SeedData.json
```

Or use PowerShell:

```powershell
$seedData = Get-Content -Path "Data\SeedData.json" -Raw
Invoke-RestMethod -Uri "https://localhost:7001/api/knowledge/upsert-batch" `
  -Method Post `
  -ContentType "application/json" `
  -Body $seedData
```

## API Endpoints

### POST /api/knowledge/query
Query the knowledge base with natural language.

**Request:**
```json
{
  "query": "What technologies do you work with?",
  "topK": 3
}
```

**Response:**
```json
{
  "matches": [
    {
      "id": "skill-1",
      "content": "Angular 20 - Expert level...",
      "category": "skill",
      "score": 0.89,
      "metadata": { "technology": "Angular", "level": "Expert" }
    }
  ]
}
```

### POST /api/knowledge/upsert
Add or update a single knowledge entry.

### POST /api/knowledge/upsert-batch
Add or update multiple knowledge entries.

### DELETE /api/knowledge/{id}
Delete a knowledge entry.

## Architecture

- **EmbeddingService**: Converts text to vectors using OpenAI's text-embedding-3-small model
- **PineconeService**: Manages vector storage and retrieval in Pinecone
- **KnowledgeController**: REST API endpoints for knowledge operations

## Customizing Knowledge Base

Edit `Data/SeedData.json` to add your own:
- Skills and expertise
- Project descriptions
- FAQ answers
- Personal bio
- Any content you want the voice assistant to know about

## Best Practices (from Pinecone docs)

1. **Metadata Structure**: Keep metadata flat (string key-value pairs). Avoid nested objects.

2. **Batch Limits**: The service automatically chunks large batches to respect Pinecone's 2MB limit.

3. **Index Dimensions**: Make sure your Pinecone index dimensions match your embedding model:
   - `text-embedding-3-small`: 1536 dimensions
   - `text-embedding-3-large`: 3072 dimensions
   - `text-embedding-ada-002`: 1536 dimensions

4. **Environment Configuration**: Your Pinecone environment can be found in the index URL. For example:
   - URL: `https://portfolio-knowledge-xxx.svc.aped-4627-b74a.pinecone.io`
   - Environment: `aped-4627-b74a`

## Troubleshooting

**Error: "Index not found"**
- Verify the index name in `appsettings.json` matches exactly what's in Pinecone Console

**Error: "Incorrect dimensions"**
- Ensure your Pinecone index dimension (1536) matches the embedding model output

**CORS errors from Angular**
- Make sure the .NET API is running and the CORS origins in `appsettings.json` match your Angular dev server URL

**Empty responses from queries**
- Verify you've seeded the database with the seed data
- Check that your API keys are correct
