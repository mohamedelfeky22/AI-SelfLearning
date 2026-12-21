# 01 - Tokens, latency, JSON output

## Goal

See what an LLM call really "costs" and how to get safe structured output from it:

1. Call Ollama `/api/chat` with three prompt sizes (short / medium / long) and read the usage numbers
   Ollama returns: `prompt_eval_count` (input tokens), `eval_count` (output tokens), durations.
2. Turn the token counts into a "what would this cost on a paid API" estimate, with a configurable price per 1M tokens.
3. Ask for JSON (`"format": "json"`) to extract invoice number, date and amount from a fake invoice,
   parse it, and **keep only the fields whose value really appears in the source text**.
4. Log every call per "user" to a CSV file and print a per-user summary.

## How to run

Ollama must be running locally with the model pulled (`ollama list`).

```powershell
cd src/01-tokens-latency-json
dotnet run
# other prices (USD per 1M tokens) and another CSV file:
dotnet run -- --price-in 0.50 --price-out 1.50 --csv my-usage.csv
```

Settings (environment variables, all optional): `OLLAMA_URL` (default `http://localhost:11434`),
`OLLAMA_MODEL` (default `qwen2.5:7b-instruct-q4_K_M`), `LAB_KEEP_ALIVE` (default `30s`).

The CSV (`usage-log.csv`) is rewritten on every run and is ignored by git.

## Real output from my run

Machine: Windows 11, CPU inference, model `qwen2.5:7b-instruct-q4_K_M`, output capped at 200 tokens (`num_predict`).

```text
Model: qwen2.5:7b-instruct-q4_K_M   Server: http://localhost:11434   keep_alive: 30s
Price assumption: 3.00 USD / 1M input tokens, 15.00 USD / 1M output tokens

== Part 1: prompt size vs tokens and latency ==
call    user     chars  prompt_tok  output_tok  tok/sec  load s  total s  est. cost USD
short   alice       59          43          38      8.4    3.45     8.87       0.000699
medium  bob        869         191          75      8.5    0.01    12.35       0.001698
long    carol     2434         478         113      8.0    0.01    23.58       0.003129

== Part 2: JSON extraction (format=json) + validation ==
-- invoice-A (user alice) --
raw model output: {   "invoice_number": "INV-2040",   "date": "14 March 2025",   "amount": "1,250.50 USD" }
  invoice_number  OK       "INV-2040" found in source text
  date            OK       "14 March 2025" found in source text
  amount          OK       "1,250.50 USD" found in source text
  validated result: {"invoice_number":"INV-2040","date":"14 March 2025","amount":"1,250.50 USD"}

-- invoice-B (user bob) --
raw model output: {   "invoice_number": "MFC-0117",   "date": null,   "amount": "1,070.00 USD" }
  invoice_number  OK       "MFC-0117" found in source text
  date            MISSING  (model returned nothing)
  amount          OK       "1,070.00 USD" found in source text
  validated result: {"invoice_number":"MFC-0117","amount":"1,070.00 USD"}

-- validator self-check with made-up values --
  "INV-9999" in invoice-A? DROPPED (not in the source text)
  "1250.50"  in invoice-A? OK (matches 1,250.50 after removing the comma)

== Part 3: usage per user (log written to usage-log.csv) ==
user     calls  prompt_tok  output_tok  total s  est. cost USD
alice        2         209          83    17.65       0.001872
bob          2         332         113    18.40       0.002691
carol        1         478         113    23.58       0.003129
ALL          5        1019         309    59.62       0.007692

At this average (0.001538 USD per call), 100,000 calls per month would cost about 153.84 USD on the paid API.
```

Things visible in these numbers:

- Generation speed is flat at about 8 tokens/sec whatever the prompt size; total time grows with the prompt
  (more input to read) and with the number of output tokens.
- The first call paid 3.45 s of model loading (`load s`); the next calls paid almost nothing because the model
  was still in memory. An earlier run with `keep_alive = 0` reloaded the model on every call (about 4-5 s each).
- ~4 characters per token for this English text (2,434 chars -> 478 prompt tokens, including the chat template).
- In this run the model did not invent anything: invoice-B has no date and the model returned `null`.
  The validator self-check shows what happens when a value is not in the text.

## What I learned (Mohamed writes this)

