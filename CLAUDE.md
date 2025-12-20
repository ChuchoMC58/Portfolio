# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

This is a full-stack portfolio application combining an Angular 20 frontend (NG/) with a .NET 10 Web API backend (Dotnet/PortfolioApi/). The application implements a voice-enabled AI assistant that uses RAG (Retrieval-Augmented Generation) to answer questions about portfolio content. The system uses OpenAI embeddings for semantic search and Pinecone as a vector database for storing and querying portfolio knowledge.

## Architecture

### Backend (.NET API)
- **Entry point**: `Dotnet/PortfolioApi/Program.cs`
- **Framework**: .NET 10 (RC build: 10.0.100-rc.1.25451.107)
- **Key Services**:
  - `IEmbeddingService` / `OpenAIEmbeddingService`: Generates embeddings using OpenAI's API
  - `IPineconeService` / `PineconeService`: Handles vector storage/retrieval with Pinecone
- **Controller**: `KnowledgeController` exposes endpoints for upserting portfolio data, querying knowledge base, and deleting entries
- **Configuration**: Uses user secrets (`dotnet user-secrets`) for API keys. Settings are bound from configuration sections: `Pinecone`, `OpenAI`, and `Cors`

### Frontend (Angular)
- **Framework**: Angular 20 with standalone components, signals, and change detection strategy OnPush
- **Styling**: Tailwind CSS v4
- **Key Components**:
  - `VoiceAssistantComponent`: Voice recognition UI that transcripts speech, queries the backend, and displays AI responses
  - Uses Web Speech API for speech recognition (continuous listening with interim results)
- **Services**:
  - `KnowledgeService`: HTTP client wrapper for backend API calls
- **Environment**: API URL configured in `NG/src/app/environment.ts` (default: http://localhost:5261)

### Data Flow
1. User speaks → Web Speech API transcripts → accumulated after 2s silence
2. Transcript sent to backend `/api/knowledge/query` endpoint
3. Backend generates embedding via OpenAI → queries Pinecone vector DB
4. Results filtered by category (skills, projects, etc.) and formatted
5. Response displayed in the voice assistant UI

## Development Commands

### .NET API
```bash
cd Dotnet/PortfolioApi

# Build the project
dotnet build

# Run the API (development)
dotnet run

# Configure API keys (stored in user secrets)
dotnet user-secrets set "OpenAI:ApiKey" "your-key"
dotnet user-secrets set "Pinecone:ApiKey" "your-key"
```

### Angular Frontend
```bash
cd NG

# Install dependencies
npm install

# Start dev server (http://localhost:4200)
npm start

# Build for production
npm build

# Run tests
npm test

# Watch mode for development builds
npm run watch
```

### Running the Full Stack
1. Start the .NET API: `cd Dotnet/PortfolioApi && dotnet run`
2. In a separate terminal, start Angular: `cd NG && npm start`
3. API runs on http://localhost:5261, Angular on http://localhost:4200

## Configuration

### API Keys & Secrets
The backend requires two API keys configured via user secrets:
- `OpenAI:ApiKey` - For generating text embeddings
- `Pinecone:ApiKey` - For vector database operations

Configure these with `dotnet user-secrets set` as shown above.

### CORS
The API allows requests from origins listed in `appsettings.json` under `Cors:AllowedOrigins`. Default is `http://localhost:4200`.

### Pinecone Settings
- **IndexName**: `portfolio-knowledge` (configured in appsettings.json)
- **Environment**: Set in `Pinecone:Environment` configuration

## Key Code Patterns

### Backend Batch Processing
The `PineconeService` uses batch processing for upserting multiple vectors with a max batch size of 100 to stay under Pinecone's 2MB limit (Dotnet/PortfolioApi/Services/PineconeService.cs:56).

### Frontend Signal-Based Architecture
The Angular app uses signals for reactive state management. The `VoiceAssistantComponent` uses effects to coordinate speech recognition lifecycle with listening state (NG/src/app/components/voice-assistant.component.ts:56).

### Voice Recognition Behavior
- Continuous listening with interim results
- Accumulates transcripts until 2 seconds of silence
- Automatically queries knowledge base after silence threshold
- Filters out "page-info" category from responses
- Returns all matches when category is "skill" or "project", otherwise returns best match

## Solution Structure

- `Portfolio.sln` - Main solution file containing the PortfolioApi project
- `Dotnet/PortfolioApi/` - .NET Web API project
- `NG/` - Angular application (separate from .sln, managed with npm/Angular CLI)
