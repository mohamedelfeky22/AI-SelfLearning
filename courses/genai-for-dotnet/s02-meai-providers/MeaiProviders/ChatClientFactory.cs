using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OllamaSharp;
using OpenAI;

namespace MeaiProviders;

public sealed record ProviderChoice(IChatClient Client, string Provider, string Model, string? Notice = null);

public static class ChatClientFactory
{
    /// <param name="gitHubToken">Comes from user-secrets only, so it is not read from <paramref name="config"/>.</param>
    public static ProviderChoice Create(IConfiguration config, string? gitHubToken)
    {
        var provider = config["Provider"] ?? "Ollama";

        if (provider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
            return Ollama(config);

        if (!provider.Equals("GitHubModels", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Unknown Provider '{provider}'. Use 'Ollama' or 'GitHubModels'.");

        if (string.IsNullOrWhiteSpace(gitHubToken))
            return Ollama(config) with
            {
                Notice = "Provider is GitHubModels but there is no GitHubModels:Token in user-secrets. Falling back to Ollama.",
            };

        var model = Required(config, "GitHubModels:Model");
        var client = new OpenAIClient(
            new ApiKeyCredential(gitHubToken),
            new OpenAIClientOptions { Endpoint = new Uri(Required(config, "GitHubModels:Endpoint")) });
        return new(client.GetChatClient(model).AsIChatClient(), "GitHubModels", model);
    }

    private static ProviderChoice Ollama(IConfiguration config)
    {
        var model = Required(config, "Ollama:Model");
        return new(new OllamaApiClient(new Uri(Required(config, "Ollama:Url")), model), "Ollama", model);
    }

    private static string Required(IConfiguration config, string key) =>
        config[key] ?? throw new InvalidOperationException($"Missing setting '{key}'.");
}
