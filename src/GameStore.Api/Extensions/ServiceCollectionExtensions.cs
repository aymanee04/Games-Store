using System.Text;
using GameStore.Api.AI.Filters;
using GameStore.Api.AI.Interfaces;
using GameStore.Api.AI.services;
using GameStore.Api.AI.Services;
using GameStore.Api.Data;
using GameStore.Api.Infrastructure;
using GameStore.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace GameStore.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration["CONN_STRING"]
            ?? throw new InvalidOperationException("CONN_STRING environment variable is missing.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        services.AddScoped<IGameService, GameService>();
        services.AddScoped<IGenreService, GenreService>();
        services.AddScoped<IStudioService, StudioService>();
        services.AddScoped<ICsvGameParser, CsvGameParser>();
        services.AddSingleton(TimeProvider.System);
        
        var ollamaHttpClient = new HttpClient
        {
            BaseAddress = new Uri(
                configuration["OLLLAMA_BASE_URL"]
                ?? throw new InvalidOperationException("OLLLAMA_BASE_URL is missing.")),
            Timeout = TimeSpan.FromMinutes(6)
        };

        services.AddKernel()
            .AddOllamaChatCompletion(
                httpClient: ollamaHttpClient,
                serviceId: "ollama",
                modelId: configuration["OLLAMA_MODEL"]
                         ?? throw new InvalidOperationException("OLLAMA_MODEL is missing."))
            .AddOpenAIChatCompletion(
                serviceId: "groq",
                modelId: configuration["GROQ_MODEL"]
                         ?? throw new InvalidOperationException("GROQ_MODEL is missing."),
                apiKey: configuration["GROQ_API_KEY"] 
                        ?? throw new InvalidOperationException("GROQ_API_KEY is missing."),
                httpClient: new HttpClient
                {
                    BaseAddress = new Uri("https://api.groq.com/openai/v1")
                });
        
        services.AddSingleton<IFunctionInvocationFilter, AiTimingFilter>();

        services.AddScoped<IConversationStore, DbConversationStore>();
        services.AddScoped<IAdminAssistantService, AdminAssistantService>();

        services.AddScoped<IDocumentExtractionService, DocumentExtractionService>();
        services.AddScoped<IGameImportService, GameImportService>();

        services.AddControllers();
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddHealthChecks();

        return services;
    }
}