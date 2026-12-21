// Exercise 02 - a small tool-calling agent, written by hand so every step is visible.
// Microsoft.Extensions.AI gives the common types (IChatClient, AIFunction, ChatMessage...),
// OllamaSharp is the IChatClient implementation that talks to the local Ollama server.
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Lab.Shared;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OllamaSharp.Models.Chat;
using ChatRole = Microsoft.Extensions.AI.ChatRole;

Console.OutputEncoding = Encoding.UTF8;

const int MaxSteps = 5;                               // hard limit on model calls per task
var llmTimeout = TimeSpan.FromSeconds(120);           // per model call
var toolTimeout = TimeSpan.FromSeconds(10);           // per tool call
string[] writeTools = ["ArchiveDocument"];            // tools that change data -> need a human "y"

using var raw = new OllamaApi();                      // only used for settings and the final unload
IChatClient client = new OllamaApiClient(new Uri(raw.BaseUrl), raw.Model);

// ---- the three tools -------------------------------------------------------------------------
var tools = new AIFunction[]
{
    AIFunctionFactory.Create(GetDocumentCount, "GetDocumentCount",
        "Returns how many documents are in a folder. Known folders: contracts, invoices, letters, hr."),
    AIFunctionFactory.Create(SearchDocuments, "SearchDocuments",
        "Keyword search over all documents. Returns matching documents with id, folder and title."),
    AIFunctionFactory.Create(ArchiveDocument, "ArchiveDocument",
        "WRITE operation: archives the document with the given id (for example DOC-004)."),
};

var options = new ChatOptions
{
    Temperature = 0,
    Tools = [.. tools],
    // Ollama-specific settings go through the raw request: keep the model loaded only briefly.
    RawRepresentationFactory = _ => new ChatRequest { KeepAlive = raw.KeepAlive },
};

const string SystemPrompt =
    "You are a careful document assistant. Use the tools to answer; never guess ids or counts. " +
    "Search before you archive so you use a real document id. " +
    "If a tool returns an error or the human denies an action, do not repeat the same call: explain what happened. " +
    "Keep the final answer short.";

// ---- tasks: from the command line, or the built-in demo scenarios ---------------------------
string[] tasks = args.Length > 0
    ? [string.Join(' ', args)]
    :
    [
        "How many documents are in the invoices folder?",
        "Find the duplicate stationery invoice and archive it.",
        "Archive the remote work policy document.",
        "How many documents are in the legal folder?",
    ];

Console.WriteLine($"Model: {raw.Model}   max steps: {MaxSteps}   LLM timeout: {llmTimeout.TotalSeconds}s   tool timeout: {toolTimeout.TotalSeconds}s");
var total = Stopwatch.StartNew();
for (int i = 0; i < tasks.Length; i++)
{
    Console.WriteLine();
    Console.WriteLine($"=== Task {i + 1}: {tasks[i]} ===");
    await RunAgentAsync(tasks[i]);
}

Console.WriteLine();
Console.WriteLine($"Archived documents at the end: {string.Join(", ", FakeDocuments.All.Where(d => d.Archived).Select(d => d.Id).DefaultIfEmpty("(none)"))}");
Console.WriteLine($"Total time: {total.Elapsed.TotalSeconds:0.0}s");
await raw.UnloadAsync();
return;

// ---- the agent loop ---------------------------------------------------------------------------
async Task RunAgentAsync(string task)
{
    var messages = new List<ChatMessage>
    {
        new(ChatRole.System, SystemPrompt),
        new(ChatRole.User, task),
    };

    for (int step = 1; step <= MaxSteps; step++)
    {
        ChatResponse response;
        var sw = Stopwatch.StartNew();
        using (var cts = new CancellationTokenSource(llmTimeout))
        {
            try
            {
                response = await client.GetResponseAsync(messages, options, cts.Token);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine($"[step {step}] STOP: the model call timed out after {llmTimeout.TotalSeconds}s.");
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[step {step}] STOP: the model call failed: {ex.GetType().Name}: {ex.Message}");
                return;
            }
        }

        messages.AddRange(response.Messages); // keep the assistant turn (with its tool calls) in the history
        var calls = response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().ToList();
        var usage = response.Usage is { } u ? $"{u.InputTokenCount} in / {u.OutputTokenCount} out tokens" : "no usage";

        if (calls.Count == 0)
        {
            Console.WriteLine($"[step {step}] model -> FINAL ANSWER ({sw.Elapsed.TotalSeconds:0.0}s, {usage})");
            Console.WriteLine("          " + response.Text.Trim().ReplaceLineEndings("\n          "));
            return;
        }

        Console.WriteLine($"[step {step}] model -> {calls.Count} tool call(s) ({sw.Elapsed.TotalSeconds:0.0}s, {usage})");
        foreach (var call in calls)
        {
            Console.WriteLine($"          call   {call.Name}({JsonSerializer.Serialize(call.Arguments)})");
            var result = await ExecuteToolAsync(call);
            Console.WriteLine($"          result {result.ReplaceLineEndings("\n                 ")}");
            messages.Add(new ChatMessage(ChatRole.Tool, [new FunctionResultContent(call.CallId, result)]));
        }
    }

    Console.WriteLine($"STOP: reached the limit of {MaxSteps} steps without a final answer.");
}

// Runs one tool call. Never throws: every problem is turned into a text result the model can read.
async Task<string> ExecuteToolAsync(FunctionCallContent call)
{
    var tool = tools.FirstOrDefault(t => t.Name == call.Name);
    if (tool is null)
        return $"ERROR: unknown tool '{call.Name}'.";

    if (writeTools.Contains(tool.Name) && !AskHuman(call))
        return "DENIED: the human operator did not approve this action. Do not retry it.";

    try
    {
        using var cts = new CancellationTokenSource(toolTimeout);
        var value = await tool.InvokeAsync(new AIFunctionArguments(call.Arguments), cts.Token);
        return value?.ToString() ?? "(no result)";
    }
    catch (OperationCanceledException)
    {
        return $"ERROR: tool '{tool.Name}' timed out after {toolTimeout.TotalSeconds}s.";
    }
    catch (Exception ex)
    {
        // The tool threw. The agent must survive this and tell the model what went wrong.
        return $"ERROR: {ex.GetType().Name}: {ex.Message}";
    }
}

// Human-in-the-loop gate for write tools. Anything other than "y" means no.
static bool AskHuman(FunctionCallContent call)
{
    Console.Write($"          APPROVAL NEEDED: run {call.Name}({JsonSerializer.Serialize(call.Arguments)})? (y/n): ");
    var answer = Console.ReadLine();
    if (Console.IsInputRedirected)
        Console.WriteLine(answer ?? "(no input -> n)"); // echo piped input so the transcript shows the decision
    return string.Equals(answer?.Trim(), "y", StringComparison.OrdinalIgnoreCase);
}

// ---- tool implementations (plain C# methods over the in-memory fake list) ----------------------
static string GetDocumentCount([Description("Folder name, for example invoices")] string folder)
{
    int count = FakeDocuments.CountInFolder(folder); // throws for an unknown folder (on purpose)
    return $"{count} documents in folder '{folder}'.";
}

static string SearchDocuments([Description("Keywords to search for")] string query)
{
    var hits = FakeDocuments.Search(query);
    return hits.Count == 0
        ? "No documents found."
        : string.Join("\n", hits.Select(d => $"{d.Id} | {d.Folder} | {d.Title}{(d.Archived ? " | ARCHIVED" : "")}"));
}

static string ArchiveDocument([Description("Document id, for example DOC-004")] string id)
{
    var doc = FakeDocuments.Get(id) ?? throw new KeyNotFoundException($"No document with id '{id}'.");
    if (doc.Archived) throw new InvalidOperationException($"Document {doc.Id} is already archived.");
    doc.Archived = true;
    return $"Document {doc.Id} ('{doc.Title}') is now archived.";
}
