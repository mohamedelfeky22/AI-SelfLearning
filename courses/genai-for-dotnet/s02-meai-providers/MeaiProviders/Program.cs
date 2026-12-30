using System.Diagnostics;
using MeaiProviders;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OllamaSharp;
using OpenTelemetry.Trace;

const string TraceSource = "S02.Chat";

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory, // where appsettings.json is copied
});

var token = new ConfigurationBuilder().AddUserSecrets<Program>().Build()["GitHubModels:Token"];
var choice = ChatClientFactory.Create(builder.Configuration, token);

builder.Services.AddDistributedMemoryCache();
builder.Services.AddOpenTelemetry().WithTracing(t => t.AddSource(TraceSource).AddConsoleExporter());

// The first Use... is the outermost layer.
builder.Services.AddChatClient(choice.Client)
    .UseLogging()
    .UseDistributedCache()
    .UseOpenTelemetry(sourceName: TraceSource);

if (choice.Notice is not null) Console.WriteLine(choice.Notice);
Console.WriteLine($"Provider: {choice.Provider}, model: {choice.Model}");

// Load the local model first, outside the pipeline, so load time is not part of call 1.
if (choice.Client is OllamaApiClient) await choice.Client.GetResponseAsync("Say OK.");

var seconds = new List<double>();
var answers = new List<string>();

using (var host = builder.Build())
{
    await host.StartAsync();
    var chat = host.Services.GetRequiredService<IChatClient>();
    var options = new ChatOptions { Temperature = 0, Seed = 42 };

    for (var call = 1; call <= 2; call++)
    {
        var watch = Stopwatch.StartNew();
        var response = await chat.GetResponseAsync("In two sentences, what is dependency injection?", options);
        seconds.Add(watch.Elapsed.TotalSeconds);
        answers.Add(response.Text);
    }

    // Unload the local model now: disposing the host also disposes the client.
    if (choice.Client is OllamaApiClient ollama)
        await foreach (var _ in ollama.GenerateAsync(new() { Model = choice.Model, KeepAlive = "0" })) { }

    await host.StopAsync();
} // disposing the host flushes the logs before the summary is printed

Console.WriteLine($"\nAnswer: {answers[0]}\n");
Console.WriteLine($"Call 1 (model):  {seconds[0] * 1000:N1} ms");
Console.WriteLine($"Call 2 (cache):  {seconds[1] * 1000:N1} ms");
Console.WriteLine($"Same answer:     {answers[0] == answers[1]}");
