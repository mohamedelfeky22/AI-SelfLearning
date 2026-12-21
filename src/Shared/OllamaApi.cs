using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Lab.Shared;

/// <summary>One /api/chat call: the text plus the usage numbers Ollama reports.</summary>
public sealed record ChatResult(
    string Content,
    int PromptTokens,
    int OutputTokens,
    double TotalSeconds,
    double LoadSeconds,
    double PromptEvalSeconds,
    double EvalSeconds,
    double WallSeconds)
{
    /// <summary>Generation speed: output tokens / time spent generating them.</summary>
    public double TokensPerSecond => EvalSeconds > 0 ? OutputTokens / EvalSeconds : 0;
}

/// <summary>
/// Minimal raw-HTTP client for a LOCAL Ollama server. No cloud, no API keys.
/// Settings come from environment variables so nothing is hard-coded per exercise:
///   OLLAMA_URL        (default http://localhost:11434)
///   OLLAMA_MODEL      (default qwen2.5:7b-instruct-q4_K_M)
///   LAB_KEEP_ALIVE    (default 30s - short, to free memory quickly; sent with every request,
///                      so it overrides the server-wide OLLAMA_KEEP_ALIVE setting)
/// </summary>
public sealed class OllamaApi : IDisposable
{
    public const string DefaultUrl = "http://localhost:11434";
    public const string DefaultModel = "qwen2.5:7b-instruct-q4_K_M";
    public const string DefaultEmbedModel = "bge-m3";

    private readonly HttpClient _http;

    public string BaseUrl { get; }
    public string Model { get; }
    public string KeepAlive { get; }
    public int NumCtx { get; init; } = 4096;

    public OllamaApi(string? model = null, TimeSpan? timeout = null)
    {
        BaseUrl = Environment.GetEnvironmentVariable("OLLAMA_URL") ?? DefaultUrl;
        Model = model ?? Environment.GetEnvironmentVariable("OLLAMA_MODEL") ?? DefaultModel;
        KeepAlive = Environment.GetEnvironmentVariable("LAB_KEEP_ALIVE") ?? "30s";
        _http = new HttpClient { BaseAddress = new Uri(BaseUrl), Timeout = timeout ?? TimeSpan.FromMinutes(5) };
    }

    public async Task<ChatResult> ChatAsync(
        string user,
        string? system = null,
        bool json = false,
        double temperature = 0,
        int? seed = null,
        int? numPredict = null,
        CancellationToken ct = default)
    {
        var messages = new JsonArray();
        if (!string.IsNullOrEmpty(system))
            messages.Add(new JsonObject { ["role"] = "system", ["content"] = system });
        messages.Add(new JsonObject { ["role"] = "user", ["content"] = user });

        var options = new JsonObject { ["temperature"] = temperature, ["num_ctx"] = NumCtx };
        if (seed is not null) options["seed"] = seed.Value;
        if (numPredict is not null) options["num_predict"] = numPredict.Value;

        var body = new JsonObject
        {
            ["model"] = Model,
            ["messages"] = messages,
            ["stream"] = false,
            ["keep_alive"] = KeepAlive,
            ["options"] = options,
        };
        if (json) body["format"] = "json";

        var sw = Stopwatch.StartNew();
        using var response = await _http.PostAsJsonAsync("/api/chat", body, ct);
        var text = await response.Content.ReadAsStringAsync(ct);
        sw.Stop();
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Ollama /api/chat returned {(int)response.StatusCode}: {text}");

        using var doc = JsonDocument.Parse(text);
        var root = doc.RootElement;
        return new ChatResult(
            Content: root.GetProperty("message").GetProperty("content").GetString() ?? "",
            PromptTokens: GetInt(root, "prompt_eval_count"),
            OutputTokens: GetInt(root, "eval_count"),
            TotalSeconds: Seconds(root, "total_duration"),
            LoadSeconds: Seconds(root, "load_duration"),
            PromptEvalSeconds: Seconds(root, "prompt_eval_duration"),
            EvalSeconds: Seconds(root, "eval_duration"),
            WallSeconds: sw.Elapsed.TotalSeconds);
    }

    /// <summary>Embeds a batch of texts with /api/embed. Returns one vector per input.</summary>
    public async Task<float[][]> EmbedAsync(IReadOnlyList<string> inputs, string? model = null, CancellationToken ct = default)
    {
        var body = new JsonObject
        {
            ["model"] = model ?? DefaultEmbedModel,
            ["input"] = new JsonArray(inputs.Select(i => (JsonNode)JsonValue.Create(i)!).ToArray()),
            ["keep_alive"] = KeepAlive,
        };
        using var response = await _http.PostAsJsonAsync("/api/embed", body, ct);
        var text = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Ollama /api/embed returned {(int)response.StatusCode}: {text}");

        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.GetProperty("embeddings").EnumerateArray()
            .Select(v => v.EnumerateArray().Select(x => x.GetSingle()).ToArray())
            .ToArray();
    }

    /// <summary>Asks Ollama to unload a model now (keep_alive = 0) so memory is freed between exercises.</summary>
    public async Task UnloadAsync(string? model = null)
    {
        try
        {
            var body = new JsonObject { ["model"] = model ?? Model, ["keep_alive"] = 0 };
            using var response = await _http.PostAsJsonAsync("/api/generate", body);
        }
        catch (Exception)
        {
            // Best effort only: the model unloads by itself after keep_alive anyway.
        }
    }

    private static int GetInt(JsonElement root, string name) =>
        root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;

    // Ollama reports durations in nanoseconds.
    private static double Seconds(JsonElement root, string name) =>
        root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() / 1e9 : 0;

    public void Dispose() => _http.Dispose();
}
