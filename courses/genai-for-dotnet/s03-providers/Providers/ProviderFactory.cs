using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OllamaSharp;
using OpenAI;

namespace Providers;

/// <summary>A provider is usable when <see cref="Client"/> is set; otherwise <see cref="Problem"/> says why.</summary>
public sealed record Provider(string Name, bool IsPaid, IChatClient? Client, string Model, string? Problem = null);

/// <summary>Copied from S02 and changed: GitHub Models removed, AzureOpenAI added.</summary>
public static class ProviderFactory
{
    public static readonly string[] Names = ["Ollama", "AzureOpenAI"];

    /// <param name="azureKey">Comes from user-secrets only, so it is not read from <paramref name="config"/>.</param>
    public static Provider Create(string name, IConfiguration config, string? azureKey) => name switch
    {
        "Ollama" => Ollama(config),
        "AzureOpenAI" => AzureOpenAI(config, azureKey),
        _ => throw new InvalidOperationException($"Unknown provider '{name}'. Use one of: {string.Join(", ", Names)}."),
    };

    /// <summary>Why a provider must not be called now, or null. Paid ones need an explicit opt-in.</summary>
    public static string? SkipReason(Provider provider, bool includePaid) => provider.Problem
        ?? (provider.IsPaid && !includePaid ? "configured but skipped: it is paid, run with --IncludePaid true" : null);

    private static Provider Ollama(IConfiguration config)
    {
        var url = config["Ollama:Url"];
        var model = config["Ollama:Model"];
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(model))
            return new("Ollama", false, null, "", "not configured (Ollama:Url and Ollama:Model)");

        return new("Ollama", false, new OllamaApiClient(new Uri(url), model), model);
    }

    private static Provider AzureOpenAI(IConfiguration config, string? key)
    {
        var endpoint = config["AzureOpenAI:Endpoint"];
        var deployment = config["AzureOpenAI:Deployment"];

        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(endpoint)) missing.Add("AzureOpenAI:Endpoint");
        if (string.IsNullOrWhiteSpace(deployment)) missing.Add("AzureOpenAI:Deployment");
        if (string.IsNullOrWhiteSpace(key)) missing.Add("AzureOpenAI:ApiKey (user-secrets)");
        if (missing.Count > 0)
            return new("AzureOpenAI", true, null, deployment ?? "", $"not configured (missing {string.Join(", ", missing)})");

        var client = new OpenAIClient(new ApiKeyCredential(key!), new OpenAIClientOptions { Endpoint = V1Endpoint(endpoint!) });
        return new("AzureOpenAI", true, client.GetChatClient(deployment).AsIChatClient(), deployment!);
    }

    /// <summary>Accepts the resource URL with or without /openai/v1. The key is only sent over https.</summary>
    public static Uri V1Endpoint(string endpoint)
    {
        var uri = new Uri(endpoint);
        if (uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("AzureOpenAI:Endpoint must start with https://");

        return new Uri($"{uri.GetLeftPart(UriPartial.Authority)}/openai/v1/");
    }
}
