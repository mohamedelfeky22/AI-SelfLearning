# 03 - MCP server (stdio)

## Goal

Write a Model Context Protocol server in C# so that an MCP client (Claude Code here) can use my tools:

- `search_documents(query)` - keyword search over the fake documents, returns id / folder / title
- `get_document(id)` - returns the full text of one document

Same in-memory fake documents as exercise 02 (`src/Shared/FakeDocuments.cs`). Transport is **stdio**: the client
starts the process and exchanges JSON-RPC messages over stdin/stdout, so the server must never write anything
else to stdout (logs go to stderr).

Package: `ModelContextProtocol` 2.5.0 (the newest version `dotnet add package --prerelease` found; it is a stable
release now) plus `Microsoft.Extensions.Hosting`.

## How to run

The server is not meant to be run by hand, a client starts it. Build it first:

```powershell
dotnet build src/03-mcp-server
```

### Use it from Claude Code

The repo root has a project file `.mcp.json`:

```json
{
  "mcpServers": {
    "lab-docs": {
      "type": "stdio",
      "command": "dotnet",
      "args": ["run", "--project", "src/03-mcp-server", "--no-build"]
    }
  }
}
```

Start `claude` in the repo root and approve the `lab-docs` server when asked. `--no-build` matters: a build would
print to stdout and break the protocol, so build once before.

The same thing with the CLI instead of the file (run from the repo root):

```powershell
# project scope: writes/updates .mcp.json in the current folder
claude mcp add --scope project lab-docs -- dotnet run --project src/03-mcp-server --no-build

# or only for me, usable from any folder (absolute path to the built dll)
claude mcp add --scope user lab-docs -- dotnet D:\Personal\AI-SelfLearing\src\03-mcp-server\bin\Debug\net10.0\03-mcp-server.dll

claude mcp list            # shows the server and its status
claude mcp remove lab-docs # undo
```

Then ask Claude Code something like: "use lab-docs to find the cleaning invoice and show me its text".

### Manual test without any client

```powershell
cd src/03-mcp-server
dotnet build
./manual-test.ps1
```

The script starts the server, writes raw JSON-RPC lines to its stdin and prints each reply.

## Real output from my run

Manual test transcript (`>>>` is what I sent, `<<<` is the server's reply, unchanged):

```text
>>> {"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"manual-test","version":"1.0"}}}
<<< {"result":{"protocolVersion":"2025-06-18","capabilities":{"logging":{},"tools":{"listChanged":true}},"serverInfo":{"name":"03-mcp-server","version":"1.0.0.0"}},"id":1,"jsonrpc":"2.0"}

>>> {"jsonrpc":"2.0","method":"notifications/initialized"}
>>> {"jsonrpc":"2.0","id":2,"method":"tools/list"}
<<< {"result":{"tools":[{"name":"search_documents","description":"Keyword search over the fake document store. Returns up to 5 matches with id, folder and title.","inputSchema":{"type":"object","properties":{"query":{"description":"Keywords to search for, for example \u0027cleaning invoice\u0027","type":"string"}},"required":["query"]},"annotations":{"readOnlyHint":true}},{"name":"get_document","description":"Returns the full text of one document by its id (for example DOC-004).","inputSchema":{"type":"object","properties":{"id":{"description":"Document id, for example DOC-004","type":"string"}},"required":["id"]},"annotations":{"readOnlyHint":true}}]},"id":2,"jsonrpc":"2.0"}

>>> {"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"search_documents","arguments":{"query":"cleaning invoice"}}}
<<< {"result":{"content":[{"type":"text","text":"[{\u0022id\u0022:\u0022DOC-005\u0022,\u0022folder\u0022:\u0022invoices\u0022,\u0022title\u0022:\u0022Invoice INV-2032 - Maple Facility Care\u0022},{\u0022id\u0022:\u0022DOC-002\u0022,\u0022folder\u0022:\u0022contracts\u0022,\u0022title\u0022:\u0022Cleaning services contract - Maple Facility Care\u0022},{\u0022id\u0022:\u0022DOC-003\u0022,\u0022folder\u0022:\u0022contracts\u0022,\u0022title\u0022:\u0022Software maintenance agreement - Lantern Systems\u0022},{\u0022id\u0022:\u0022DOC-004\u0022,\u0022folder\u0022:\u0022invoices\u0022,\u0022title\u0022:\u0022Invoice INV-2031 - Lantern Systems\u0022},{\u0022id\u0022:\u0022DOC-006\u0022,\u0022folder\u0022:\u0022invoices\u0022,\u0022title\u0022:\u0022Invoice INV-2040 - Quill Stationery\u0022}]"}]},"id":3,"jsonrpc":"2.0"}

>>> {"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"get_document","arguments":{"id":"DOC-005"}}}
<<< {"result":{"content":[{"type":"text","text":"{\u0022id\u0022:\u0022DOC-005\u0022,\u0022folder\u0022:\u0022invoices\u0022,\u0022title\u0022:\u0022Invoice INV-2032 - Maple Facility Care\u0022,\u0022body\u0022:\u0022Cleaning services for March. Amount due 950 USD. One extra deep-cleaning visit charged at 120 USD. Total 1,070 USD.\u0022}"}]},"id":4,"jsonrpc":"2.0"}

>>> {"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"get_document","arguments":{"id":"DOC-999"}}}
<<< {"result":{"content":[{"type":"text","text":"An error occurred invoking \u0027get_document\u0027: No document with id \u0027DOC-999\u0027. Use search_documents to find valid ids."}],"isError":true},"id":5,"jsonrpc":"2.0"}

server exit code: 0
```

Also checked:

- The exact command from `.mcp.json` (`dotnet run --project src/03-mcp-server --no-build`, started from the repo
  root) answers `initialize` with clean JSON on the first stdout line.
- `claude mcp list` in the repo root shows
  `lab-docs: dotnet run --project src/03-mcp-server --no-build - Pending approval`, so Claude Code finds the
  project server.
- After approving `lab-docs`, it was used from inside a Claude Code session with the prompt "use lab-docs to find
  the cleaning invoice and show me its text". Claude Code called `search_documents("cleaning invoice")`, which
  returned DOC-005 (`invoices`, "Invoice INV-2032 - Maple Facility Care") as the first of 5 matches, then
  `get_document("DOC-005")`, which returned the full text: "Cleaning services for March. Amount due 950 USD. One
  extra deep-cleaning visit charged at 120 USD. Total 1,070 USD."

Notes from the transcript:

- A tool error is a normal result with `"isError": true`, not a JSON-RPC error. Only `McpException` messages are
  passed to the client; with a plain `ArgumentException` the reply was just "An error occurred invoking 'get_document'."
- The keyword search is naive: "cleaning invoice" also returns every document that only contains "invoice".
- `\u0022` is an escaped `"`: the tool result is a JSON string carried inside the JSON-RPC message.

## What I learned (Mohamed writes this)

