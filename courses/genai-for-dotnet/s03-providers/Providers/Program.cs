using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OllamaSharp;
using Providers;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json")
    .AddEnvironmentVariables()
    .AddCommandLine(args)
    .Build();
var azureKey = new ConfigurationBuilder().AddUserSecrets<Program>().Build()["AzureOpenAI:ApiKey"];
var includePaid = config.GetValue<bool>("IncludePaid"); // paid providers cost money: off unless asked

var rows = new List<string>();
var notes = new List<string>();
var replies = new List<(string, Call)>();

foreach (var name in ProviderFactory.Names)
{
    var provider = ProviderFactory.Create(name, config, azureKey);
    var skip = ProviderFactory.SkipReason(provider, includePaid);
    if (skip is not null)
    {
        notes.Add($"{name}: {skip}.");
        continue;
    }

    var client = provider.Client!;
    var options = new ChatOptions { MaxOutputTokens = 300 };
    if (!provider.IsPaid)
    {
        options.Temperature = 0; // not sent to Azure: some models there reject it
        await client.GetResponseAsync("Say OK."); // warm-up: model load time is not measured
    }

    var calls = await Benchmark.RunAsync(client, options);
    rows.Add(Benchmark.Row(name, provider.Model, calls));
    replies.AddRange(calls.Select(c => (name, c)));

    if (client is OllamaApiClient ollama)
        await foreach (var _ in ollama.GenerateAsync(new() { Model = provider.Model, KeepAlive = "0" })) { } // unload
}

var report = Benchmark.Report(rows, notes, replies, DateTime.Now);
File.WriteAllText("results.md", report);
Console.WriteLine(report);
