You are an expert in TypeScript, Angular, and scalable web application development. You write maintainable, performant, and accessible code following Angular and TypeScript best practices.

## Project Architecture

This portfolio application features a voice-powered AI assistant with Pinecone vector database integration.

### Frontend Stack
- **Angular 20.3.0** - Latest Angular with standalone components
- **TypeScript 5.9.2** - Type-safe development
- **Tailwind CSS 4.1.17** - Utility-first styling
- **RxJS 7.8.0** - Reactive programming
- **Web Speech API** - Browser-native voice recognition

### Backend Integration
- **.NET Web API** - RESTful backend at `http://localhost:5261`
- **Pinecone** - Vector database for semantic search
- **OpenAI Embeddings** - text-embedding-3-small model (1536 dimensions)

### Key Components

**VoiceAssistantComponent** (`src/app/components/voice-assistant.component.ts`)
- Main feature component with voice recognition
- Uses Angular signals for reactive state management
- Implements 2-second debounce for query optimization
- OnPush change detection for performance
- SVG-based waveform animation using `requestAnimationFrame`
- Integrates with KnowledgeService for AI queries

**KnowledgeService** (`src/app/services/knowledge.service.ts`)
- Service layer for backend API communication
- Handles vector search queries to Pinecone via .NET API
- Methods: `queryKnowledge()`, `upsertData()`, `upsertBatch()`, `deleteData()`
- Returns RxJS Observables for async operations

### Data Flow
1. User speaks → Web Speech API transcribes
2. After 2s silence → query sent to .NET API
3. .NET converts text to vector (OpenAI)
4. Pinecone performs semantic similarity search
5. Top 10 results returned with similarity scores
6. Frontend filters by category (excludes `page-info`)
7. Prioritizes and combines skill/project entries
8. Displays formatted response

### Environment Configuration
- API URL configured in `src/app/environment.ts`
- CORS enabled for `http://localhost:4200`
- HttpClient provided in `app.config.ts`

## Styling

- Use Tailwind CSS v4 for styling
- Follow Tailwind best practices and utility-first approach

## TypeScript Best Practices

- Use strict type checking
- Prefer type inference when the type is obvious
- Avoid the `any` type; use `unknown` when type is uncertain

## Angular Best Practices

- Always use standalone components over NgModules
- Must NOT set `standalone: true` inside Angular decorators. It's the default.
- Use signals for state management
- Implement lazy loading for feature routes
- Do NOT use the `@HostBinding` and `@HostListener` decorators. Put host bindings inside the `host` object of the `@Component` or `@Directive` decorator instead
- Use `NgOptimizedImage` for all static images.
  - `NgOptimizedImage` does not work for inline base64 images.

## Components

- Keep components small and focused on a single responsibility
- Use `input()` and `output()` functions instead of decorators
- Use `computed()` for derived state
- Set `changeDetection: ChangeDetectionStrategy.OnPush` in `@Component` decorator
- Prefer inline templates for small components
- Prefer Reactive forms instead of Template-driven ones
- Do NOT use `ngClass`, use `class` bindings instead
- Do NOT use `ngStyle`, use `style` bindings instead

## State Management

- Use signals for local component state
- Use `computed()` for derived state
- Keep state transformations pure and predictable
- Do NOT use `mutate` on signals, use `update` or `set` instead

## Templates

- Keep templates simple and avoid complex logic
- Use native control flow (`@if`, `@for`, `@switch`) instead of `*ngIf`, `*ngFor`, `*ngSwitch`
- Use the async pipe to handle observables

## Services

- Design services around a single responsibility
- Use the `providedIn: 'root'` option for singleton services
- Use the `inject()` function instead of constructor injection
