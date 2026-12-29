# Rules for this course folder

## Data and secrets

- Synthetic data only. Never use any code, data, names or documents from my employer
  (Intalio / New DMS).
- No secrets in the repo: API keys and tokens only via `dotnet user-secrets` or environment
  variables. `.gitignore` must cover `.env`, secrets files, `bin` and `obj`.

## Providers

- Default provider: local Ollama (free).
- Cloud providers (GitHub Models / OpenAI / Azure) are optional and switched by configuration.

## Every exercise

- .NET 10 console app (a web app only if the section needs one), C#,
  `Microsoft.Extensions.AI` where possible, short `Program.cs`.
- A README with:
  - **How to run**
  - **Results**: only numbers actually measured on my machine, with model name and date.
  - **What I learned**: left empty. I write it myself.
- The build must pass. Add xUnit tests where there is logic to test (parsing, chunking,
  similarity, tools).

## Git

- One commit per section with a clear message.
- Push to `origin main` only after build and tests pass.
- Never force-push. Never skip hooks.
