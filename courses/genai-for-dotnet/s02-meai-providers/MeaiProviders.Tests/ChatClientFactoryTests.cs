using MeaiProviders;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OllamaSharp;

public class ChatClientFactoryTests
{
    private static IConfiguration Config(string? provider) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Provider"] = provider,
            ["Ollama:Url"] = "http://localhost:11434",
            ["Ollama:Model"] = "llama3.2",
            ["GitHubModels:Endpoint"] = "https://models.github.ai/inference",
            ["GitHubModels:Model"] = "openai/gpt-4o-mini",
        })
        .Build();

    [Theory]
    [InlineData("Ollama")]
    [InlineData("ollama")]
    [InlineData(null)]
    public void Ollama_or_nothing_gives_the_Ollama_client(string? provider)
    {
        var choice = ChatClientFactory.Create(Config(provider), gitHubToken: null);

        Assert.IsType<OllamaApiClient>(choice.Client);
        Assert.Null(choice.Notice);
    }

    [Fact]
    public void GitHubModels_with_a_token_gives_the_OpenAI_client()
    {
        var choice = ChatClientFactory.Create(Config("GitHubModels"), "not-a-real-token");

        Assert.NotNull(choice.Client.GetService<OpenAI.Chat.ChatClient>());
        Assert.Equal("GitHubModels", choice.Provider);
        var metadata = choice.Client.GetService<ChatClientMetadata>()!;
        Assert.Equal("models.github.ai", metadata.ProviderUri!.Host);
        Assert.Equal("openai/gpt-4o-mini", metadata.DefaultModelId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void GitHubModels_without_a_token_falls_back_to_Ollama_and_says_so(string? token)
    {
        var choice = ChatClientFactory.Create(Config("GitHubModels"), token);

        Assert.IsType<OllamaApiClient>(choice.Client);
        Assert.Equal("Ollama", choice.Provider);
        Assert.Contains("Falling back to Ollama", choice.Notice);
    }

    [Fact]
    public void Unknown_provider_is_an_error() =>
        Assert.Throws<InvalidOperationException>(() => ChatClientFactory.Create(Config("Nope"), null));
}
