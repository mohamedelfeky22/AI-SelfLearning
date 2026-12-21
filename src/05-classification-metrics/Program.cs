// Exercise 05 - classic baselines vs an LLM for a simple binary classification ("complaint" or not).
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Lab.Ex05;
using Lab.Shared;

Console.OutputEncoding = Encoding.UTF8;
var inv = CultureInfo.InvariantCulture;
var data = Dataset.All;
Console.WriteLine($"Samples: {data.Count} ({data.Count(s => s.IsComplaint)} complaints, {data.Count(s => !s.IsComplaint)} not; {data.Count(s => s.Lang == "en")} English, {data.Count(s => s.Lang == "ar")} Arabic)");
Console.WriteLine();

var runs = new List<(string Name, Metrics M, double Seconds, List<Sample> Wrong, string Note)>();

// ---- (a1) keyword rule --------------------------------------------------------------------------
{
    var sw = Stopwatch.StartNew();
    var m = new Metrics();
    var wrong = new List<Sample>();
    foreach (var s in data)
    {
        bool predicted = KeywordClassifier.IsComplaint(s.Text);
        m.Add(s.IsComplaint, predicted);
        if (predicted != s.IsComplaint) wrong.Add(s);
    }
    runs.Add(("Keyword rule", m, sw.Elapsed.TotalSeconds, wrong, "fixed word list, no training"));
}

// ---- (a2) Naive Bayes, leave-one-out: train on 39, test on the 1 left out, 40 times -----------
{
    var sw = Stopwatch.StartNew();
    var m = new Metrics();
    var wrong = new List<Sample>();
    foreach (var s in data)
    {
        var nb = new NaiveBayes();
        nb.Train(data.Where(x => x.Id != s.Id));
        bool predicted = nb.IsComplaint(s.Text);
        m.Add(s.IsComplaint, predicted);
        if (predicted != s.IsComplaint) wrong.Add(s);
    }
    runs.Add(("Naive Bayes", m, sw.Elapsed.TotalSeconds, wrong, "leave-one-out, trained on the other 39"));

    // Sanity check of the implementation: trained AND tested on the same 40 it should be near perfect.
    // This number says nothing about new messages (it is memorisation), so it stays out of the table.
    var all = new NaiveBayes();
    all.Train(data);
    int memorised = data.Count(s => all.IsComplaint(s.Text) == s.IsComplaint);
    Console.WriteLine($"Naive Bayes sanity check (train = test, memorisation only): {memorised}/{data.Count} correct");
}

// ---- (b) LLM, zero-shot ---------------------------------------------------------------------------
if (!args.Contains("--no-llm"))
{
    const string SystemPrompt =
        "You classify customer messages for a logistics company. " +
        "A complaint expresses dissatisfaction with a product or service, even when it is polite or sarcastic. " +
        "Questions, requests, confirmations and thanks are not complaints. " +
        "Answer with JSON only: {\"label\": \"complaint\"} or {\"label\": \"not_complaint\"}.";

    using var ollama = new OllamaApi();
    var sw = Stopwatch.StartNew();
    var m = new Metrics();
    var wrong = new List<Sample>();
    int invalid = 0, promptTokens = 0, outputTokens = 0;
    foreach (var s in data)
    {
        var r = await ollama.ChatAsync("Message: " + s.Text, system: SystemPrompt, json: true, numPredict: 20);
        promptTokens += r.PromptTokens;
        outputTokens += r.OutputTokens;
        bool? predicted = ParseLabel(r.Content);
        if (predicted is null) invalid++;
        m.Add(s.IsComplaint, predicted ?? false); // unreadable answer counts as "not complaint"
        if ((predicted ?? false) != s.IsComplaint) wrong.Add(s);
        Console.Write('.');
    }
    Console.WriteLine();
    Console.WriteLine();
    runs.Add(($"LLM ({ollama.Model})", m, sw.Elapsed.TotalSeconds, wrong,
        $"zero-shot, {promptTokens} prompt + {outputTokens} output tokens, {invalid} unreadable answers"));
    await ollama.UnloadAsync();
}

// ---- report ---------------------------------------------------------------------------------------
foreach (var (name, m, seconds, wrong, note) in runs)
{
    Console.WriteLine($"== {name} ({note}) ==");
    Console.WriteLine("                      predicted complaint   predicted not");
    Console.WriteLine($"  actual complaint    {m.TP,10} (TP)      {m.FN,8} (FN)");
    Console.WriteLine($"  actual not          {m.FP,10} (FP)      {m.TN,8} (TN)");
    Console.WriteLine($"  wrong ids: {(wrong.Count == 0 ? "(none)" : string.Join(", ", wrong.Select(w => $"{w.Id}{(w.IsComplaint ? " (missed)" : " (false alarm)")}")))}");
    Console.WriteLine();
}

Console.WriteLine("| Classifier | Accuracy | Precision | Recall | F1 | Total time | Per message |");
Console.WriteLine("|------------|---------:|----------:|-------:|---:|-----------:|------------:|");
foreach (var (name, m, seconds, _, _) in runs)
    Console.WriteLine($"| {name} | {P(m.Accuracy)} | {P(m.Precision)} | {P(m.Recall)} | {P(m.F1)} | {seconds.ToString("0.000", inv)} s | {(seconds / data.Count * 1000).ToString("0.00", inv)} ms |");
Console.WriteLine();

Console.WriteLine("Accuracy by language:");
foreach (var (name, _, _, wrong, _) in runs)
{
    int en = data.Count(s => s.Lang == "en"), ar = data.Count(s => s.Lang == "ar");
    Console.WriteLine($"  {name,-36} English {en - wrong.Count(w => w.Lang == "en")}/{en}   Arabic {ar - wrong.Count(w => w.Lang == "ar")}/{ar}");
}
return;

string P(double v) => (v * 100).ToString("0.0", inv) + "%";

static bool? ParseLabel(string json)
{
    try
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("label", out var label)) return null;
        return label.GetString()?.Trim().ToLowerInvariant() switch
        {
            "complaint" => true,
            "not_complaint" or "not complaint" => false,
            _ => null,
        };
    }
    catch (JsonException)
    {
        return null;
    }
}
