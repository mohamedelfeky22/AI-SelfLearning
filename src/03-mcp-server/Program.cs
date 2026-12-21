// Exercise 03 - an MCP server over stdio.
// The client (Claude Code, or any MCP client) starts this process and talks JSON-RPC over stdin/stdout.
// IMPORTANT: stdout belongs to the protocol. Never Console.WriteLine here; logs go to stderr.
using System.ComponentModel;
using System.Text.Json;
using Lab.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Server;

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace); // everything to stderr
builder.Logging.SetMinimumLevel(LogLevel.Warning);

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<DocumentTools>();

await builder.Build().RunAsync();

/// <summary>The two read-only tools this server exposes. Same fake documents as exercise 02.</summary>
[McpServerToolType]
public sealed class DocumentTools
{
    private static readonly JsonSerializerOptions Json = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    [McpServerTool(Name = "search_documents", ReadOnly = true)]
    [Description("Keyword search over the fake document store. Returns up to 5 matches with id, folder and title.")]
    public static string SearchDocuments([Description("Keywords to search for, for example 'cleaning invoice'")] string query)
    {
        var hits = FakeDocuments.Search(query);
        return JsonSerializer.Serialize(hits.Select(d => new { id = d.Id, folder = d.Folder, title = d.Title }), Json);
    }

    [McpServerTool(Name = "get_document", ReadOnly = true)]
    [Description("Returns the full text of one document by its id (for example DOC-004).")]
    // McpException messages are sent to the client; other exception types are hidden behind a generic error.
    public static string GetDocument([Description("Document id, for example DOC-004")] string id)
    {
        var doc = FakeDocuments.Get(id)
            ?? throw new McpException($"No document with id '{id}'. Use search_documents to find valid ids.");
        return JsonSerializer.Serialize(new { id = doc.Id, folder = doc.Folder, title = doc.Title, body = doc.Body }, Json);
    }
}
