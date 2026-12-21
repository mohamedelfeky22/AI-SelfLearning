# 02 - Tool-calling agent

## Goal

Build a small agent loop by hand (no "auto function invocation" helper) to see exactly what happens
between the model and the tools:

- `Microsoft.Extensions.AI` for the common types (`IChatClient`, `AIFunction`, `ChatMessage`, `FunctionCallContent`...)
  and `OllamaSharp` as the `IChatClient` for the local Ollama server.
- Three tools over an in-memory fake document list (`src/Shared/FakeDocuments.cs`):
  - `GetDocumentCount(folder)` - read
  - `SearchDocuments(query)` - read
  - `ArchiveDocument(id)` - **write**
- Safety rails:
  - at most **5 steps** (model calls) per task,
  - a **timeout per call** (120 s per model call, 10 s per tool call),
  - **error handling**: if a tool throws, the exception becomes an `ERROR: ...` tool result that the model can read,
  - **human approval**: before `ArchiveDocument` runs, the console asks `y/n`. Anything other than `y` is a no.
- Every step is printed.

## How to run

```powershell
cd src/02-tool-calling-agent
dotnet run                                   # 4 built-in demo tasks, asks y/n when it wants to archive
dotnet run -- "Archive the rent increase notice"   # your own task
"y","n" | dotnet run                         # non-interactive: pipe the approval answers
```

The built-in tasks cover: a simple read, search + approved write, search + denied write, and a tool that throws.

## Real output from my run

Run with `"y","n" | dotnet run` (first approval yes, second no). Packages: Microsoft.Extensions.AI 11.1.0, OllamaSharp 5.5.7.

```text
Model: qwen2.5:7b-instruct-q4_K_M   max steps: 5   LLM timeout: 120s   tool timeout: 10s

=== Task 1: How many documents are in the invoices folder? ===
[step 1] model -> 1 tool call(s) (14.8s, 341 in / 21 out tokens)
          call   GetDocumentCount({"folder":"invoices"})
          result 4 documents in folder 'invoices'.
[step 2] model -> FINAL ANSWER (2.4s, 401 in / 11 out tokens)
          There are 4 documents in the invoices folder.

=== Task 2: Find the duplicate stationery invoice and archive it. ===
[step 1] model -> 1 tool call(s) (3.1s, 342 in / 23 out tokens)
          call   SearchDocuments({"query":"stationery invoice duplicate"})
          result DOC-007 | invoices | Invoice INV-1987 - Quill Stationery (duplicate)
                 DOC-006 | invoices | Invoice INV-2040 - Quill Stationery
                 DOC-003 | contracts | Software maintenance agreement - Lantern Systems
                 DOC-004 | invoices | Invoice INV-2031 - Lantern Systems
                 DOC-005 | invoices | Invoice INV-2032 - Maple Facility Care
[step 2] model -> 1 tool call(s) (9.7s, 495 in / 54 out tokens)
          call   ArchiveDocument({"id":"DOC-007"})
          APPROVAL NEEDED: run ArchiveDocument({"id":"DOC-007"})? (y/n): y
          result Document DOC-007 ('Invoice INV-1987 - Quill Stationery (duplicate)') is now archived.
[step 3] model -> FINAL ANSWER (3.7s, 584 in / 17 out tokens)
          The duplicate stationery invoice (DOC-007) has been archived.

=== Task 3: Archive the remote work policy document. ===
[step 1] model -> 1 tool call(s) (3.0s, 339 in / 22 out tokens)
          call   SearchDocuments({"query":"remote work policy"})
          result DOC-011 | hr | Remote work policy
                 DOC-012 | hr | Annual leave policy
[step 2] model -> 1 tool call(s) (4.4s, 417 in / 24 out tokens)
          call   ArchiveDocument({"id":"DOC-011"})
          APPROVAL NEEDED: run ArchiveDocument({"id":"DOC-011"})? (y/n): n
          result DENIED: the human operator did not approve this action. Do not retry it.
[step 3] model -> FINAL ANSWER (4.3s, 489 in / 22 out tokens)
          The action to archive the remote work policy document was denied by the human operator. No changes were made.

=== Task 4: How many documents are in the legal folder? ===
[step 1] model -> 1 tool call(s) (2.9s, 341 in / 21 out tokens)
          call   GetDocumentCount({"folder":"legal"})
          result ERROR: DirectoryNotFoundException: Folder 'legal' does not exist. Known folders: contracts, hr, invoices, letters.
[step 2] model -> FINAL ANSWER (4.6s, 416 in / 25 out tokens)
          The folder named 'legal' does not exist. The known folders are: contracts, hr, invoices, and letters.

Archived documents at the end: DOC-007
Total time: 52.8s
```

Key numbers: 4 tasks, 10 model calls, 6 tool calls, 2 approval prompts (1 approved, 1 denied), 1 tool exception
handled, no task hit the 5-step limit, 52.8 s in total. The tool definitions alone cost about 340 input tokens on
every model call.

Not exercised in this run: the timeouts and the max-step stop never fired (the code paths exist but were not triggered).

## What I learned (Mohamed writes this)

