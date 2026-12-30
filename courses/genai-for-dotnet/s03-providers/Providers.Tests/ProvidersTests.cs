using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OllamaSharp;
using Providers;

public class ProvidersTests
{
    private static IConfiguration Config(string endpoint = "", string deployment = "") => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ollama:Url"] = "http://localhost:11434",
            ["Ollama:Model"] = "llama3.2",
            ["AzureOpenAI:Endpoint"] = endpoint,
            ["AzureOpenAI:Deployment"] = deployment,
        })
        .Build();

    [Fact]
    public void Ollama_is_free_and_uses_the_Ollama_client()
    {
        var provider = ProviderFactory.Create("Ollama", Config(), null);

        Assert.IsType<OllamaApiClient>(provider.Client);
        Assert.False(provider.IsPaid);
    }

    [Fact]
    public void AzureOpenAI_with_full_config_is_a_paid_OpenAI_client()
    {
        var provider = ProviderFactory.Create("AzureOpenAI", Config("https://example.openai.azure.com", "my-deployment"), "not-a-real-key");

        Assert.True(provider.IsPaid);
        Assert.NotNull(provider.Client!.GetService<OpenAI.Chat.ChatClient>());
        var metadata = provider.Client!.GetService<ChatClientMetadata>()!;
        Assert.Equal("https://example.openai.azure.com/openai/v1/", metadata.ProviderUri!.ToString());
        Assert.Equal("my-deployment", metadata.DefaultModelId);
    }

    [Theory]
    [InlineData("", "d", "k", "AzureOpenAI:Endpoint")]
    [InlineData("https://example.openai.azure.com", "", "k", "AzureOpenAI:Deployment")]
    [InlineData("https://example.openai.azure.com", "d", null, "AzureOpenAI:ApiKey")]
    public void AzureOpenAI_with_a_missing_setting_is_not_configured(string endpoint, string deployment, string? key, string missing)
    {
        var provider = ProviderFactory.Create("AzureOpenAI", Config(endpoint, deployment), key);

        Assert.Null(provider.Client);
        Assert.Contains(missing, provider.Problem);
    }

    [Fact]
    public void A_configured_paid_provider_is_skipped_unless_opted_in()
    {
        var azure = ProviderFactory.Create("AzureOpenAI", Config("https://example.openai.azure.com", "d"), "not-a-real-key");
        var ollama = ProviderFactory.Create("Ollama", Config(), null);

        Assert.Contains("--IncludePaid true", ProviderFactory.SkipReason(azure, includePaid: false));
        Assert.Null(ProviderFactory.SkipReason(azure, includePaid: true));
        Assert.Null(ProviderFactory.SkipReason(ollama, includePaid: false));
    }

    [Theory]
    [InlineData("https://example.openai.azure.com/")]
    [InlineData("https://example.openai.azure.com/openai/v1/")]
    public void V1Endpoint_adds_the_path_once(string endpoint) =>
        Assert.Equal("https://example.openai.azure.com/openai/v1/", ProviderFactory.V1Endpoint(endpoint).ToString());

    [Fact]
    public void V1Endpoint_rejects_http() =>
        Assert.Throws<InvalidOperationException>(() => ProviderFactory.V1Endpoint("http://example.openai.azure.com"));

    [Theory]
    [InlineData(new double[] { 5, 1, 3 }, 3)]
    [InlineData(new double[] { 4, 1, 3, 2 }, 2.5)]
    [InlineData(new double[] { 7 }, 7)]
    public void Median_is_p50(double[] values, double expected) => Assert.Equal(expected, Benchmark.Median(values));

    [Theory]
    [InlineData("""{"name":"a","price":1.5,"tags":["x","y","z"]}""", true)]
    [InlineData("""{"name":"a","price":"1.5","tags":["x","y","z"]}""", false)]
    [InlineData("""{"name":"a","price":1,"tags":["x"]}""", false)]
    [InlineData("""Here it is: {"name":"a","price":1,"tags":["x","y","z"]}""", false)]
    [InlineData("""["a"]""", false)]
    public void IsValidProductJson_checks_the_whole_reply(string text, bool expected) =>
        Assert.Equal(expected, Benchmark.IsValidProductJson(text));

    [Fact]
    public void Row_leaves_failed_calls_out_of_latency_and_tokens()
    {
        var row = Benchmark.Row("P", "m",
        [
            new("a", 1, 10, 2, "ok"),
            new("b", 99, null, null, "", "boom"),
            new(Benchmark.JsonPrompt, 3, 10, 2, "not json"),
        ]);

        Assert.Equal("| P | m | 2/3 | 2.00 | 3.00 | 20 | 4 | no |", row);
    }
}
