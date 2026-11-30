
using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel.Primitives;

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

            "OpenAICompatible" => new OpenAIClient(
                    new ApiKeyCredential(apiKey),
                    new OpenAIClientOptions
                    {
                        Endpoint = new Uri(config["AI:Endpoint"]
                            ?? throw new InvalidOperationException("Missing AI:Endpoint")),
                        NetworkTimeout = TimeSpan.FromSeconds(60),
                        RetryPolicy = new ClientRetryPolicy(maxRetries: 1)
                    })
                .GetChatClient(model)
                .AsIChatClient(),

            "Anthropic" => new Anthropic.AnthropicClient(
                    new Anthropic.Core.ClientOptions { ApiKey = apiKey })
                .AsIChatClient(model, 2048),

            _ => throw new InvalidOperationException($"Unknown AI provider: {provider}")
        };
    }
}
