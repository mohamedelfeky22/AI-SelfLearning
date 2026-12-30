# S02: provider switching and middleware with Microsoft.Extensions.AI

A console app on the Generic Host. One `IChatClient` is registered in DI, built from
configuration, and wrapped in logging, a distributed (in-memory) cache and OpenTelemetry.
It asks the same question twice: the second answer comes from the cache.

## Pipeline

```mermaid
flowchart LR
    App[Program.cs] --> Log[UseLogging]
    Log --> Cache{UseDistributedCache}
    Cache -- hit --> Back[cached answer]
    Cache -- miss --> Otel[UseOpenTelemetry<br/>console exporter]
    Otel --> Factory[IChatClient from ChatClientFactory]
    Factory -- Provider = Ollama --> Ollama[(local Ollama)]
    Factory -- Provider = GitHubModels --> GH[(OpenAI-compatible endpoint)]
```

The order matters. Logging is outside the cache, so both calls are logged. OpenTelemetry is
inside the cache, so only a real model call produces a span: two calls, one span.

## How to run

Needs .NET SDK 10 and a local Ollama with `llama3.2`.

```powershell
cd courses/genai-for-dotnet/s02-meai-providers
dotnet test MeaiProviders.Tests
dotnet run --project MeaiProviders
```

## How to switch provider

`Provider` is read from [appsettings.json](MeaiProviders/appsettings.json), an environment
variable or the command line:

```powershell
dotnet run --project MeaiProviders -- --Provider GitHubModels
```

The token is read **only** from user-secrets:

```powershell
dotnet user-secrets set "GitHubModels:Token" "<your token>" --project MeaiProviders
```

Without a token the app says so and falls back to Ollama.

> **GitHub Models has been retired** (30 July 2026, see the
> [GitHub changelog](https://github.blog/changelog/2026-07-01-github-models-is-being-fully-retired-on-july-30-2026)).
> The course option is kept to show how switching works, but a real call to the default
> endpoint will not work. It was not run here. `GitHubModels:Endpoint` and `GitHubModels:Model`
> are settings, so another OpenAI-compatible service can be put there (also not tried).

## Results

Measured on 2026-12-30 on my machine, model `llama3.2` on local Ollama, temperature 0, seed 42.
The model was loaded before call 1, so load time is not included.

| Run | Call 1 (model) | Call 2 (cache) |
|-----|---------------:|---------------:|
| `Provider=Ollama` | 9,292.8 ms | 28.3 ms |
| `Provider=GitHubModels`, no token (fell back to Ollama) | 9,356.0 ms | 32.0 ms |

In both runs the two answers were identical and only call 1 produced an OpenTelemetry span.
The cache lives in memory, so it is empty again on the next run.

## What I learned

