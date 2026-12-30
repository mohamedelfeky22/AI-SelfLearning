using System.Diagnostics;
using System.Text;
using Chat;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OllamaSharp;

var config = new ConfigurationBuilder().AddEnvironmentVariables().AddCommandLine(args).Build();
var model = config["Chat:Model"] ?? "llama3.2";
var budget = config.GetValue("Chat:TokenBudget", 2000);
var streaming = config.GetValue("Chat:Stream", true);
var summaryBudget = budget / 4;

var ollama = new OllamaApiClient(new Uri(config["Ollama:Url"] ?? "http://localhost:11434"), model);
IChatClient chat = ollama;
var options = new ChatOptions { Temperature = 0, Seed = 42 };
var system = new ChatMessage(ChatRole.System, "You are a helpful assistant. Answer in at most three sentences.");
List<ChatMessage> history = [system];
double? firstToken = null, total = null;
long? inputTokens = null;

Console.OutputEncoding = Encoding.UTF8;
if (!Console.IsInputRedirected) Console.InputEncoding = Encoding.UTF8;
await chat.GetResponseAsync("Say OK."); // load the model so it is not part of the first timing
Console.WriteLine($"Model {model}, streaming {(streaming ? "on" : "off")}, budget {budget} estimated tokens.");
Console.WriteLine("Commands: /reset /history /stats /exit");

while (true)
{
    Console.Write("\n> ");
    var input = Console.ReadLine()?.Trim();
    if (input is null or "/exit") break;
    if (Console.IsInputRedirected) Console.WriteLine(input); // show scripted input in the transcript
    if (input.Length == 0) continue;

    if (input == "/reset")
    {
        history = [system];
        firstToken = total = null;
        inputTokens = null;
        Console.WriteLine("History cleared.");
    }
    else if (input == "/history")
    {
        foreach (var m in history) Console.WriteLine($"[{m.Role}] {m.Text}");
    }
    else if (input == "/stats")
    {
        Console.WriteLine($"Turns in history: {history.Count(m => m.Role == ChatRole.User)}");
        Console.WriteLine($"Estimated tokens: {HistoryTrimmer.Estimate(history)} of {budget}");
        Console.WriteLine($"Last request, input tokens reported by the model: {inputTokens?.ToString() ?? "-"}");
        Console.WriteLine($"Last time to first token: {firstToken?.ToString("0.00 s") ?? "-"}, total: {total?.ToString("0.00 s") ?? "-"}");
    }
    else if (input.StartsWith('/'))
    {
        Console.WriteLine("Unknown command.");
    }
    else
    {
        await SendAsync(input);
    }
}

await foreach (var _ in ollama.GenerateAsync(new() { Model = model, KeepAlive = "0" })) { } // unload

async Task SendAsync(string input)
{
    history.Add(new(ChatRole.User, input));

    var before = HistoryTrimmer.Estimate(history);
    var watch = Stopwatch.StartNew();
    var fit = await HistoryTrimmer.FitAsync(history, budget, summaryBudget,
        (previous, dropped) => Summarizer.SummarizeAsync(chat, previous, dropped, summaryBudget));
    history = fit.Messages;
    if (fit.DroppedMessages > 0)
        Console.WriteLine($"[trim] {before} > {budget}: dropped {fit.DroppedMessages} oldest messages, " +
            $"{(fit.Summarized ? "summarized them" : "no summary")}; now {HistoryTrimmer.Estimate(history)} " +
            $"({watch.Elapsed.TotalSeconds:0.00} s)");

    watch.Restart();
    firstToken = null;
    var updates = new List<ChatResponseUpdate>();
    if (streaming)
    {
        await foreach (var update in chat.GetStreamingResponseAsync(history, options))
        {
            if (update.Text.Length > 0) firstToken ??= watch.Elapsed.TotalSeconds;
            Console.Write(update.Text);
            updates.Add(update);
        }
    }
    var response = streaming ? updates.ToChatResponse() : await chat.GetResponseAsync(history, options);
    total = watch.Elapsed.TotalSeconds;
    if (!streaming)
    {
        firstToken = total; // nothing is shown before the whole reply is there
        Console.Write(response.Text);
    }

    history.Add(new(ChatRole.Assistant, response.Text));
    inputTokens = response.Usage?.InputTokenCount;
    Console.WriteLine($"\n[first token {firstToken:0.00} s, total {total:0.00} s]");
}
