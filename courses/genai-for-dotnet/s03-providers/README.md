# S03: LLM providers

A small benchmark: 5 fixed prompts against every configured provider. Setup, cost and cleanup
for each provider are in [PROVIDERS.md](PROVIDERS.md).

Providers: `Ollama` (default, free) and `AzureOpenAI` (optional, paid).

**About reuse:** the provider factory is a changed **copy** of the S02 one, not a reference.
S02 is a console app that still has the retired GitHub Models option, and this benchmark needs
every configured provider at once instead of one chosen provider. A copy also leaves S02 as it
was measured.

## How to run

Needs .NET SDK 10 and a local Ollama with `llama3.2`.

```powershell
cd courses/genai-for-dotnet/s03-providers
dotnet test Providers.Tests
dotnet run --project Providers      # prints the report and writes results.md
```

A paid provider is **never called** unless you pass `--IncludePaid true`, even when it is fully
configured. How to configure Azure: [PROVIDERS.md](PROVIDERS.md#azure-ai-foundry).

## Results

Measured on 2026-12-30 on my machine, model `llama3.2` on local Ollama, temperature 0, one run,
max 300 output tokens, after one warm-up call. All replies: [results.md](results.md).

| Provider | Model | Calls OK | p50 (s) | Max (s) | Input tokens | Output tokens | Valid JSON |
|----------|-------|---------:|--------:|--------:|-------------:|--------------:|:----------:|
| Ollama | llama3.2 | 5/5 | 6.71 | 9.41 | 219 | 164 | no |
| AzureOpenAI | not configured | - | - | - | - | - | - |

- **Valid JSON: no.** The reply was a correct object followed by one extra `"` character, so
  parsing fails. No JSON mode or schema was used: this tests the prompt alone.
- **Calls OK** means the call returned, not that the answer is right. For example, the Arabic
  translation says Saturday where the English says Monday.
- p50 of 5 calls is simply the middle one. The prompts differ in length of answer, so p50 and
  max mostly show that, not how stable the provider is.

## What I learned

