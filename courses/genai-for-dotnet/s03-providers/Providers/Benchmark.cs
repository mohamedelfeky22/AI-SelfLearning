using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Providers;

public sealed record Call(string Prompt, double Seconds, long? InputTokens, long? OutputTokens, string Text, string? Error = null);

public static class Benchmark
{
    public const string JsonPrompt =
        "Return only a JSON object, no other text, for an invented product: " +
        "\"name\" (string), \"price\" (number), \"tags\" (array of 3 strings).";

    public static readonly string[] Prompts =
    [
        "In one sentence, what is an embedding?",
        "Translate to Arabic: The meeting is moved to Monday morning.",
        "A shop sells 3 notebooks for 12 dollars. What do 7 notebooks cost? Answer with the number only.",
        "Write a two line product description for an invented desk lamp.",
        JsonPrompt,
    ];

    public static async Task<List<Call>> RunAsync(IChatClient client, ChatOptions options)
    {
        var calls = new List<Call>();
        foreach (var prompt in Prompts)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                var response = await client.GetResponseAsync(prompt, options);
                calls.Add(new(prompt, watch.Elapsed.TotalSeconds,
                    response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount, response.Text));
            }
            catch (Exception e)
            {
                calls.Add(new(prompt, watch.Elapsed.TotalSeconds, null, null, "", e.Message));
            }
        }
        return calls;
    }

    /// <summary>Median: the middle value, or the mean of the two middle values.</summary>
    public static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
    }

    /// <summary>Strict: the whole reply is the object. Code fences or extra text make it invalid.</summary>
    public static bool IsValidProductJson(string text)
    {
        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            return root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String
                && root.TryGetProperty("price", out var price) && price.ValueKind == JsonValueKind.Number
                && root.TryGetProperty("tags", out var tags) && tags.ValueKind == JsonValueKind.Array
                && tags.GetArrayLength() == 3
                && tags.EnumerateArray().All(t => t.ValueKind == JsonValueKind.String);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static string Row(string provider, string model, IReadOnlyList<Call> calls)
    {
        // Latency and tokens come from successful calls only.
        var ok = calls.Where(c => c.Error is null).ToList();
        if (ok.Count == 0) return $"| {provider} | {model} | 0/{calls.Count} | n/a | n/a | n/a | n/a | n/a |";

        var json = ok.SingleOrDefault(c => c.Prompt == JsonPrompt);
        var validJson = json is null ? "n/a" : IsValidProductJson(json.Text) ? "yes" : "no";

        return string.Create(CultureInfo.InvariantCulture,
            $"| {provider} | {model} | {ok.Count}/{calls.Count} | {Median(ok.Select(c => c.Seconds)):0.00} | {ok.Max(c => c.Seconds):0.00} | {Total(ok, c => c.InputTokens)} | {Total(ok, c => c.OutputTokens)} | {validJson} |");
    }

    public static string Report(IEnumerable<string> rows, IEnumerable<string> notes, IEnumerable<(string Provider, Call Call)> replies, DateTime date)
    {
        var md = new StringBuilder();
        md.AppendLine("# Provider benchmark results").AppendLine();
        md.AppendLine($"Measured on {date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}: 5 fixed prompts, one run each, max 300 output tokens.").AppendLine();
        md.AppendLine("| Provider | Model | Calls OK | p50 (s) | Max (s) | Input tokens | Output tokens | Valid JSON |");
        md.AppendLine("|----------|-------|---------:|--------:|--------:|-------------:|--------------:|:----------:|");
        foreach (var row in rows) md.AppendLine(row);
        md.AppendLine();
        foreach (var note in notes) md.AppendLine($"- {note}");
        md.AppendLine().AppendLine("## Replies");
        foreach (var (provider, call) in replies)
        {
            md.AppendLine().AppendLine($"**{provider}** - {call.Prompt}").AppendLine();
            md.AppendLine("````text").AppendLine(call.Error is null ? call.Text.Trim() : $"ERROR: {call.Error}").AppendLine("````");
        }
        return md.ToString();
    }

    private static string Total(List<Call> calls, Func<Call, long?> pick) =>
        calls.All(c => pick(c) is not null) ? calls.Sum(c => pick(c)!.Value).ToString(CultureInfo.InvariantCulture) : "n/a";
}
