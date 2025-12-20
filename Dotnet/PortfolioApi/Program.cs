using OpenAI.Extensions;
using Pinecone;
using PortfolioApi.Models;
using PortfolioApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Configure settings
var pineconeSettings = builder.Configuration.GetSection("Pinecone").Get<PineconeSettings>()
    ?? throw new InvalidOperationException("Pinecone settings not configured");
var openAISettings = builder.Configuration.GetSection("OpenAI").Get<OpenAISettings>()
    ?? throw new InvalidOperationException("OpenAI settings not configured");

// Configure CORS
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:4200" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    {
        policy.WithOrigins(corsOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Register Pinecone client
builder.Services.AddSingleton(sp =>
    new PineconeClient(pineconeSettings.ApiKey));

// Register OpenAI service
builder.Services.AddOpenAIService(settings =>
{
    settings.ApiKey = openAISettings.ApiKey;
});

// Register application services
builder.Services.AddScoped<IEmbeddingService, OpenAIEmbeddingService>();
builder.Services.AddScoped<IPineconeService>(sp =>
{
    var pineconeClient = sp.GetRequiredService<PineconeClient>();
    var embeddingService = sp.GetRequiredService<IEmbeddingService>();
    return new PineconeService(pineconeClient, embeddingService, pineconeSettings.IndexName);
});

// Register RAG service - switch between implementations:
// builder.Services.AddScoped<IRagService, RagService>();        // Manual implementation
builder.Services.AddScoped<IRagService, LangChainRagService>();  // LangChain implementation

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("AllowAngular");

app.UseAuthorization();

app.MapControllers();

app.Run();
