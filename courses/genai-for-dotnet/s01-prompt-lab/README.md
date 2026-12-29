# S01: Prompt Lab

Classify 12 synthetic customer messages (6 English, 6 Arabic, 3 per label) into
`Complaint`, `Question`, `Praise` or `Request`, and compare 3 prompt styles on 2 local models.

| Style | What is sent | How the answer is read |
|-------|--------------|------------------------|
| zero-shot | task + message | exactly one label word in the reply |
| few-shot | task + 3 examples + message | exactly one label word in the reply |
| system+json | system prompt with label definitions, message as user turn, JSON schema | strict: the whole reply is `{"label":"..."}` |

The messages and correct labels are in [PromptLab/messages.json](PromptLab/messages.json).
The 3 examples are not part of the 12 messages. They cover `Complaint`, `Question` and
`Request`; there is no `Praise` example.

## How to run

Needs .NET SDK 10 and a local Ollama.

```powershell
ollama pull llama3.2
ollama pull qwen2.5:7b-instruct-q4_K_M
cd courses/genai-for-dotnet/s01-prompt-lab
dotnet test PromptLab.Tests
dotnet run --project PromptLab     # prints the table and writes results.md
```

Optional environment variables: `OLLAMA_URL`, `LAB_MODELS` (comma-separated model names).
This exercise runs on Ollama only; no cloud provider is wired in.

## Results

Measured on 2026-12-29 on my machine, one run, temperature 0, seed 42.
Full output with every wrong answer: [results.md](results.md).

| Model | Prompt style | Accuracy | Unparsed | Avg latency (s) | Input tokens | Output tokens |
|-------|--------------|---------:|---------:|----------------:|-------------:|--------------:|
| llama3.2 | zero-shot | 11/12 (91.7%) | 0 | 2.92 | 828 | 30 |
| llama3.2 | few-shot | 8/12 (66.7%) | 2 | 3.47 | 1380 | 48 |
| llama3.2 | system+json | 11/12 (91.7%) | 0 | 3.87 | 1489 | 90 |
| qwen2.5:7b-instruct-q4_K_M | zero-shot | 11/12 (91.7%) | 0 | 5.97 | 872 | 30 |
| qwen2.5:7b-instruct-q4_K_M | few-shot | 12/12 (100.0%) | 0 | 6.69 | 1436 | 30 |
| qwen2.5:7b-instruct-q4_K_M | system+json | 11/12 (91.7%) | 0 | 7.72 | 1338 | 90 |

### SLM vs LLM (small model vs bigger model)

`llama3.2` is the small model here and `qwen2.5:7b` the bigger one. Both run locally.

- With zero-shot and with JSON, both got 11 of 12. The bigger model was **not** more accurate.
- The bigger model took about twice as long per message (6.0 to 7.7 s against 2.9 to 3.9 s).
- The difference showed with few-shot: the small model got worse, the bigger one got better.

### What few-shot changed

- **qwen2.5:7b:** 11/12 to 12/12. That is one message.
- **llama3.2:** 11/12 to 8/12. Twice it replied with a list of labels instead of one label.
  It also marked two messages as `Complaint` that were not complaints.
- It cost more: about 60 to 70% more input tokens and a bit more time per message.

So examples did not automatically help. Why the small model got worse was not tested.

### Other observations

- 7 of the 8 wrong answers were on Arabic messages.
- JSON with a schema gave a readable answer every time, but not a more correct one.
  It used 3 times the output tokens of a one-word answer.

### Limits

12 messages is very small: one message is 8.3 points. Treat these numbers as a first look,
not as a ranking of the models. Latency is from one run and depends on what else the machine
was doing.

## What I learned

