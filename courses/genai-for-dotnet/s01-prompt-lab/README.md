# S01: Prompt Lab

Classify 12 synthetic customer messages (6 English, 6 Arabic, 3 per label) into
`Complaint`, `Question`, `Praise` or `Request`, and compare 4 prompt styles on 2 local models.

| Style | What is sent | How the answer is read |
|-------|--------------|------------------------|
| zero-shot | task + message | exactly one label word in the reply |
| few-shot | task + 3 examples + message | exactly one label word in the reply |
| few-shot-4 | task + 4 examples, one per label + message | exactly one label word in the reply |
| system+json | system prompt with label definitions, message as user turn, JSON schema | strict: the whole reply is `{"label":"..."}` |

The messages and correct labels are in [PromptLab/messages.json](PromptLab/messages.json).
No example is part of the 12 messages. `few-shot` has examples for `Complaint`, `Question` and
`Request` only. `few-shot-4` has the same three plus one Arabic `Praise` example.

## How to run

Needs .NET SDK 10 and a local Ollama.

```powershell
ollama pull llama3.2
ollama pull qwen2.5:7b-instruct-q4_K_M
cd courses/genai-for-dotnet/s01-prompt-lab
dotnet test PromptLab.Tests
dotnet run --project PromptLab     # prints the table and writes results.md
```

Optional environment variables: `OLLAMA_URL`, `LAB_MODELS` (comma-separated model names),
`LAB_STYLES` (comma-separated style names; `results.md` then holds only those).
This exercise runs on Ollama only; no cloud provider is wired in.

## Results

Measured on my machine, temperature 0, seed 42, one run per row. `few-shot-4` was measured on
2026-12-30, all other rows on 2026-12-29. Latency of rows from different days is not a fair comparison.
Full output with every wrong answer: [results.md](results.md).

| Model | Prompt style | Accuracy | Unparsed | Avg latency (s) | Input tokens | Output tokens |
|-------|--------------|---------:|---------:|----------------:|-------------:|--------------:|
| llama3.2 | zero-shot | 11/12 (91.7%) | 0 | 2.92 | 828 | 30 |
| llama3.2 | few-shot | 8/12 (66.7%) | 2 | 3.47 | 1380 | 48 |
| llama3.2 | system+json | 11/12 (91.7%) | 0 | 3.87 | 1489 | 90 |
| llama3.2 | few-shot-4 | 6/12 (50.0%) | 2 | 4.77 | 1680 | 50 |
| qwen2.5:7b-instruct-q4_K_M | zero-shot | 11/12 (91.7%) | 0 | 5.97 | 872 | 30 |
| qwen2.5:7b-instruct-q4_K_M | few-shot | 12/12 (100.0%) | 0 | 6.69 | 1436 | 30 |
| qwen2.5:7b-instruct-q4_K_M | system+json | 11/12 (91.7%) | 0 | 7.72 | 1338 | 90 |
| qwen2.5:7b-instruct-q4_K_M | few-shot-4 | 12/12 (100.0%) | 0 | 11.70 | 1736 | 30 |

### SLM vs LLM (small model vs bigger model)

`llama3.2` is the small model here and `qwen2.5:7b` the bigger one. Both run locally.

- With zero-shot and with JSON, both got 11 of 12. The bigger model was **not** more accurate.
- The bigger model took about twice as long per message (6.0 to 7.7 s against 2.9 to 3.9 s).
- The difference showed with few-shot: the small model got worse, the bigger one got better.

### What few-shot changed

- **qwen2.5:7b:** 11/12 to 12/12 with 3 or 4 examples. That is one message.
- **llama3.2:** 11/12 to 8/12. Twice it replied with a list of labels instead of one label.
  It also marked two messages as `Complaint` that were not complaints.
- It cost more: about 60 to 70% more input tokens and a bit more time per message.

### One example per label (`few-shot-4`)

- **llama3.2:** 6/12, worse than with 3 examples (8/12). All three `Praise` messages were
  marked `Complaint`, although this prompt has a `Praise` example. Zero-shot got all three right.
- **qwen2.5:7b:** 12/12, the same as with 3 examples.
- Input tokens were about double those of zero-shot.

So examples did not automatically help, and the missing `Praise` example does not explain why
the small model got worse. The real reason was not tested.

### Other observations

- 12 of the 14 wrong answers were on Arabic messages.
- JSON with a schema gave a readable answer every time, but not a more correct one.
  It used 3 times the output tokens of a one-word answer.

### Limits

12 messages is very small: one message is 8.3 points. Treat these numbers as a first look,
not as a ranking of the models. Latency is from one run and depends on what else the machine
was doing.

## What I learned

