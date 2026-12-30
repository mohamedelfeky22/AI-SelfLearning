# S04: structured extraction and other text tasks

Synthetic data in [TextCases/data.json](TextCases/data.json): 10 short invoices and letters
(5 English, 5 Arabic) with ground truth, 6 reviews and 3 Arabic lines. All companies are invented.

| Task | How |
|------|-----|
| Extraction | `GetResponseAsync<Invoice>`, a C# record; then validated (date parses, total > 0, currency and category in the allowed list) |
| Anomaly | the model only reads the line amounts; **C# adds them up** and compares with the total. One invoice (AR2) is planted with a wrong total |
| Sentiment | structured output, compared with the expected label |
| Summary, translation | plain text, shown in [results.md](results.md), not scored |

Extraction is run twice: with the **schema only**, and with the schema plus **rules written in the
prompt**.

## How to run

Needs .NET SDK 10 and a local Ollama.

```powershell
cd courses/genai-for-dotnet/s04-text-use-cases
dotnet test TextCases.Tests
dotnet run --project TextCases        # llama3.2; writes results.md
$env:LAB_MODELS = "llama3.2,qwen2.5:7b-instruct-q4_K_M"; dotnet run --project TextCases
```

## Results

Measured on 2026-12-30 on my machine, local Ollama, temperature 0, seed 42, one run.

### Extraction accuracy (correct values out of 10 documents; 5 per language)

| Model | Prompt | Language | vendor | date | total | currency | category | All fields |
|-------|--------|----------|:------:|:----:|:-----:|:--------:|:--------:|:----------:|
| llama3.2 | schema only | English | 5/5 | 1/5 | 5/5 | 5/5 | 0/5 | 16/25 |
| llama3.2 | schema only | Arabic | 5/5 | 1/5 | 5/5 | 0/5 | 0/5 | 11/25 |
| llama3.2 | schema + rules | English | 5/5 | 5/5 | 5/5 | 5/5 | 5/5 | 25/25 |
| llama3.2 | schema + rules | Arabic | 5/5 | 4/5 | 5/5 | 4/5 | 4/5 | 22/25 |
| qwen2.5:7b-instruct-q4_K_M | schema only | English | 5/5 | 1/5 | 5/5 | 5/5 | 0/5 | 16/25 |
| qwen2.5:7b-instruct-q4_K_M | schema only | Arabic | 5/5 | 1/5 | 5/5 | 0/5 | 0/5 | 11/25 |
| qwen2.5:7b-instruct-q4_K_M | schema + rules | English | 5/5 | 5/5 | 5/5 | 5/5 | 5/5 | 25/25 |
| qwen2.5:7b-instruct-q4_K_M | schema + rules | Arabic | 5/5 | 5/5 | 5/5 | 5/5 | 5/5 | 25/25 |

### Checks

| Model | Prompt | Failed validation | Line amounts exact | Flagged as total mismatch | Avg per document |
|-------|--------|------------------:|:------------------:|---------------------------|-----------------:|
| llama3.2 | schema only | 10 of 10 | 7/8 | AR2 | 10.50 s |
| llama3.2 | schema + rules | 0 of 10 | 8/8 | AR2 | 10.56 s |
| qwen2.5:7b-instruct-q4_K_M | schema only | 10 of 10 | 7/8 | EN1, AR2 | 24.73 s |
| qwen2.5:7b-instruct-q4_K_M | schema + rules | 0 of 10 | 8/8 | AR2 | 26.30 s |

"Line amounts exact" counts the 8 documents that have item lines.

### Other tasks

| Model | Sentiment | Summaries that are one line |
|-------|:---------:|:---------------------------:|
| llama3.2 | 5/6 | 10/10 |
| qwen2.5:7b-instruct-q4_K_M | 6/6 | 10/10 |

The translations of both models read as correct to me. Summaries are not all correct: for
example `llama3.2` says AR2 "has paid" the amount, which is only due.

## What the results show

- **The JSON schema fixes the shape, not the meaning.** The descriptions on the record did not
  steer the models: dates stayed as written, and Arabic currencies stayed as Arabic words. Writing
  the same rules into the prompt fixed almost all of it.
- **Passing validation is not being correct.** `llama3.2` with rules had 0 validation errors and
  still 3 wrong values: `SAR` for a UAE dirham invoice, day and month swapped in one date, and one
  wrong category.
- **A right flag can come from a wrong reading.** With schema only, AR2 was flagged by both models,
  but `llama3.2` had read only one of its two lines. `qwen2.5:7b` also flagged EN1, a correct
  invoice, after reading one of three lines.

## Limits

The rules were written **after** seeing the schema-only mistakes, on these same 10 documents. So
the "schema + rules" scores are optimistic; new documents would be a fairer test. The documents
are also short and clean.

## What I learned

