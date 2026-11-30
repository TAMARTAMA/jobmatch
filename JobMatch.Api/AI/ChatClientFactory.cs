using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Extensions.AI;
using OpenAI;

namespace JobMatch.Api.AI;

public static class ChatClientFactory
{
    public static IChatClient Create(IConfiguration config)
    {
        var provider = config["AI:Provider"] ?? "Gemini";
        var model = config["AI:Model"]
            ?? throw new InvalidOperationException("Missing AI:Model in appsettings.json");
        var apiKey = config["AI:ApiKey"]
            ?? throw new InvalidOperationException("Missing AI:ApiKey. Set it with dotnet user-secrets.");

        return provider switch
        {
            "Gemini" => new Google.GenAI.Client(apiKey: apiKey)
                .AsIChatClient(model),

            "OpenAICompatible" => CreateOpenAIClient(config, apiKey)
                .GetChatClient(model)
                .AsIChatClient(),

            "Anthropic" => new Anthropic.AnthropicClient(
                    new Anthropic.Core.ClientOptions { ApiKey = apiKey })
                .AsIChatClient(model, 2048),

            _ => throw new InvalidOperationException($"Unknown AI provider: {provider}")
        };
    }

    // שלב 5: מודל שהופך טקסט לווקטור (embedding)
    public static IEmbeddingGenerator<string, Embedding<float>> CreateEmbeddingGenerator(IConfiguration config)
    {
        var provider = config["AI:Provider"] ?? "Gemini";
        var model = config["AI:EmbeddingModel"]
            ?? throw new InvalidOperationException("Missing AI:EmbeddingModel in appsettings.json");
        var apiKey = config["AI:ApiKey"]
            ?? throw new InvalidOperationException("Missing AI:ApiKey. Set it with dotnet user-secrets.");

        return provider switch
        {
            // 768 מספרים לכל טקסט: מספיק לחיפוש, וקטן פי 4 מברירת המחדל
            "Gemini" => new Google.GenAI.Client(apiKey: apiKey)
                .AsIEmbeddingGenerator(model, defaultModelDimensions: 768),

            "OpenAICompatible" => CreateOpenAIClient(config, apiKey)
                .GetEmbeddingClient(model)
                .AsIEmbeddingGenerator(),

            _ => throw new InvalidOperationException($"Provider {provider} has no embeddings in this project")
        };
    }

    private static OpenAIClient CreateOpenAIClient(IConfiguration config, string apiKey) =>
        new(new ApiKeyCredential(apiKey), new OpenAIClientOptions
        {
            Endpoint = new Uri(config["AI:Endpoint"]
                ?? throw new InvalidOperationException("Missing AI:Endpoint")),
            NetworkTimeout = TimeSpan.FromSeconds(60),
            RetryPolicy = new ClientRetryPolicy(maxRetries: 1)
        });
}