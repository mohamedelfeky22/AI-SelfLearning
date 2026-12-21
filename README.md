# AI-SelfLearing

Personal practice repo: small C# console exercises around LLM basics, all running against a **local Ollama** server.

- Synthetic data only (invented companies, people and numbers).
- No cloud APIs and no API keys. Everything talks to `http://localhost:11434`.
- One console project per exercise under `src/`, one solution file at the root.

## Requirements

- .NET SDK 10 (`dotnet --version`)
- Ollama running locally with `qwen2.5:7b-instruct-q4_K_M` (chat) and `bge-m3` (embeddings, exercise 04 only)

## Exercises

| # | Folder | Topic |
|---|--------|-------|
| 01 | [src/01-tokens-latency-json](src/01-tokens-latency-json) | Tokens, latency, cost estimate, JSON output with validation, usage log per user |
| 02 | [src/02-tool-calling-agent](src/02-tool-calling-agent) | Tool calling agent loop with Microsoft.Extensions.AI + OllamaSharp, human approval for the write tool |
| 03 | [src/03-mcp-server](src/03-mcp-server) | MCP server (stdio) that Claude Code can use |
| 04 | [src/04-rag-eval](src/04-rag-eval) | Chunking, hand-written BM25, embeddings, hybrid search, recall@k on a golden set |
| 05 | [src/05-classification-metrics](src/05-classification-metrics) | Keyword / Naive Bayes baseline vs LLM classifier, confusion matrix and metrics |
| 06 | [src/06-llm-judge](src/06-llm-judge) | LLM as a judge: agreement with human labels and stability between two runs |

Each folder has its own README with the goal, how to run it and the real output of a run.

## Results of my run

Windows 11, CPU inference, `qwen2.5:7b-instruct-q4_K_M` and `bge-m3`, .NET SDK 10.0.201. Details are in each folder.

| Exercise | Builds | Ran | Key numbers |
|----------|:------:|:---:|-------------|
| 01-tokens-latency-json | yes | yes | 43 / 191 / 478 prompt tokens -> 8.9 / 12.4 / 23.6 s; about 8 tokens/sec; 5 calls = 0.0077 USD at 3 / 15 USD per 1M tokens; 5 of 6 fields extracted and validated, 1 correctly empty |
| 02-tool-calling-agent | yes | yes | 4 tasks, 10 model calls, 6 tool calls, 1 archive approved, 1 denied, 1 tool exception handled, 52.8 s |
| 03-mcp-server | yes | yes | 2 tools listed, 3 tool calls over raw JSON-RPC (2 ok, 1 expected error); approved and used from Claude Code: `search_documents` + `get_document` found DOC-005 (cleaning invoice) with its full text |
| 04-rag-eval | yes | yes | recall@1: BM25 58-67%, embeddings 91.7%, hybrid 67-75%; recall@3: 83.3% / 100% / 91.7% |
| 05-classification-metrics | yes | yes | accuracy: keyword rule 50%, Naive Bayes 30%, LLM 95% (F1 94.7%); 0.03 ms vs 1,692 ms per message |
| 06-llm-judge | yes | yes | agreement with human 100% (run 1) and 90% (run 2); 1 of 10 verdicts changed between runs |

## Run

```powershell
dotnet build
cd src/01-tokens-latency-json
dotnet run
```

Run one exercise at a time to stay light on memory. Models are kept loaded for only 30 seconds
(`LAB_KEEP_ALIVE`) and each exercise asks Ollama to unload the model when it ends.

Optional environment variables: `OLLAMA_URL`, `OLLAMA_MODEL`, `LAB_KEEP_ALIVE`.

`src/Shared` holds two small source files that are linked into the projects that need them
(a raw-HTTP Ollama helper and the fake document list used by exercises 02 and 03).
