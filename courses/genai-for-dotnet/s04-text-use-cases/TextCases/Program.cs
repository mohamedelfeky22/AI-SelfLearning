using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.AI;
using OllamaSharp;
using TextCases;

var url = new Uri(Environment.GetEnvironmentVariable("OLLAMA_URL") ?? "http://localhost:11434");
var models = (Environment.GetEnvironmentVariable("LAB_MODELS") ?? "llama3.2").Split(',');
var data = Data.Load();
var runs = new List<ModelRun>();

foreach (var model in models)
{
    var ollama = new OllamaApiClient(new HttpClient { BaseAddress = url, Timeout = TimeSpan.FromMinutes(10) }, model);
    IChatClient chat = ollama;
    await chat.GetResponseAsync("Say OK."); // warm-up: model load time is not measured
    var tasks = new TextTasks(chat);
    var run = new ModelRun(model, [], [], [], []);

    foreach (var (prompt, withRules) in new[] { ("schema only", false), ("schema + rules", true) })
    {
        var results = new List<Extracted>();
        var watch = Stopwatch.StartNew();
        foreach (var d in data.Documents)
        {
            results.Add(new(d, await tasks.ExtractAsync(d.Text, withRules)));
            Console.WriteLine($"{model} {prompt}: extracted {d.Id}");
        }
        run.Extractions.Add(new(prompt, results, watch.Elapsed.TotalSeconds));
    }

    foreach (var d in data.Documents) run.Summaries.Add((d, await tasks.SummarizeAsync(d.Text)));
    foreach (var r in data.Reviews) run.Sentiments.Add((r, await tasks.SentimentAsync(r.Text)));
    foreach (var t in data.Translations) run.Translations.Add((t, await tasks.TranslateAsync(t.Arabic)));
    runs.Add(run);

    await foreach (var _ in ollama.GenerateAsync(new() { Model = model, KeepAlive = "0" })) { } // unload
}

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine(Report.Tables(runs));
File.WriteAllText("results.md", Report.Markdown(runs, DateTime.Now));
