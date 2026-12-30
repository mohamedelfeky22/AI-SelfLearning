# S05: streaming chat with a history budget

A console chat with a system prompt, history and streaming output. The history is kept under a
token budget.

## How the budget works

1. Before each request the size of the whole history is **estimated** (about 4 characters per
   token, 2 for non-ASCII text such as Arabic, plus 4 per message). It is not a real tokenizer.
2. Over budget: the oldest turns are dropped, a turn being a question and its answer. The newest
   turn is always kept.
3. The dropped turns, with any earlier summary, are summarized by the model into one
   `Earlier conversation:` message. A quarter of the budget is set aside for it.
4. A `[trim]` line says what happened and how long it took.

The logic is a function on a list of messages
([HistoryTrimmer.cs](Chat/HistoryTrimmer.cs)) and is unit tested without a model.

Two limits: once the history is near the budget, it is trimmed and summarized again on almost
every turn, and each time costs one extra model call. And a single message larger than the
budget is sent as it is.

## How to run

Needs .NET SDK 10 and a local Ollama with `llama3.2`.

```powershell
cd courses/genai-for-dotnet/s05-chat-streaming
dotnet test Chat.Tests
dotnet run --project Chat
dotnet run --project Chat -- --Chat:TokenBudget 500 --Chat:Stream false
```

Settings: `Chat:TokenBudget` (default 2000), `Chat:Stream` (default true), `Chat:Model`,
`Ollama:Url`. Commands in the chat: `/reset`, `/history`, `/stats`, `/exit`.

Scripted input, from Git Bash:

```bash
dotnet run --project Chat -- --Chat:TokenBudget 500 < conversation.txt
```

## Results

Measured on 2026-12-30 on my machine, `llama3.2` on local Ollama (CPU load about 15% just
before), temperature 0, seed 42.

### Streaming on vs off

The five questions in [questions.txt](questions.txt), each with an empty history, run twice per
mode and alternating (on, off, on, off), so 10 replies per mode. Model already loaded. Run with
`dotnet run --project Chat -- --Chat:Stream true < questions.txt` (then `false`).

| Streaming | First visible text, median (min - max) | Total, median (min - max) |
|-----------|---------------------------------------:|--------------------------:|
| on | **2.96 s** (2.34 - 3.69) | 7.12 s (5.14 - 10.70) |
| off | **7.25 s** (5.48 - 10.28) | 7.25 s (5.48 - 10.28) |

The replies were identical in all four runs. Streaming did not make the answer finish sooner in
any meaningful way; it showed the first words about 4 seconds earlier. With streaming off, the
first visible text is the whole reply.

### Scripted conversation (budget 500)

[conversation.txt](conversation.txt) has 8 turns: a few facts first, unrelated questions, then a
question about those facts. History was trimmed and summarized three times, before turns 6, 7
and 8:

```text
[trim] 566 > 500: dropped 4 oldest messages, summarized them; now 419
[trim] 523 > 500: dropped 2 oldest messages, summarized them; now 426
[trim] 518 > 500: dropped 2 oldest messages, summarized them; now 444

> What are my name, the garden name, its budget and its opening date?
You are Sami, the garden is Palm Corner Community Garden, the budget is $750, and the opening date is March 15th.
```

By then the first two turns existed only in the summary, so the answer came from it.

**This failed at first.** My first summarizer prompt contained `Previous summary: (none)`, and
`llama3.2` replied "There is no previous summary to summarize". All facts were lost and the model
said it did not know them. The prompt was changed; a small model needs a very plain one.

Timings of this long conversation are not reported: they ranged from 3 s to 55 s to the first
token for similar turns while the machine was busy with other work.

## What I learned

