using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.AI;
using OllamaSharp;
using PromptLab;

var url = new Uri(Environment.GetEnvironmentVariable("OLLAMA_URL") ?? "http://localhost:11434");
var models = (Environment.GetEnvironmentVariable("LAB_MODELS") ?? "llama3.2,qwen2.5:7b-instruct-q4_K_M").Split(',');
var messages = JsonSerializer.Deserialize<List<Message>>(
    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "messages.json")), JsonSerializerOptions.Web)!;

var only = Environment.GetEnvironmentVariable("LAB_STYLES")?.Split(',');
var styles = PromptStyle.All.Where(s => only?.Contains(s.Name) ?? true).ToArray();

var runs = new List<Run>();
foreach (var model in models)
{
    var ollama = new OllamaApiClient(url, model);
    IChatClient chat = ollama;
    await chat.GetResponseAsync("Say OK."); // warm-up: model load time is not measured

    foreach (var style in styles)
    {
        var options = new ChatOptions { Temperature = 0, Seed = 42, MaxOutputTokens = 30, ResponseFormat = style.Format };
        var answers = new List<Answer>();
        foreach (var message in messages)
        {
            var watch = Stopwatch.StartNew();
            var response = await chat.GetResponseAsync(style.Build(message.Text), options);
            answers.Add(new(message, response.Text, style.Parse(response.Text), watch.Elapsed.TotalSeconds,
                response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount));
            Console.WriteLine($"{model} {style.Name}: {answers.Count}/{messages.Count}");
        }
        runs.Add(new(model, style.Name, answers));
    }

    // Unload this model before loading the next one.
    await foreach (var _ in ollama.GenerateAsync(new() { Model = model, KeepAlive = "0" })) { }
}

Console.WriteLine();
Console.WriteLine(Report.Table(runs));
File.WriteAllText("results.md", Report.Markdown(runs, DateTime.Now));
Console.WriteLine($"Written: {Path.GetFullPath("results.md")}");
