# GenAI for .NET: Build LLM Apps with OpenAI and Ollama

Exercises for the Udemy course by Mehmet Ozkaya:
<https://www.udemy.com/course/genai-for-net-build-llm-apps-with-openai-and-ollama/>

One exercise folder per course section. All exercises follow [RULES.md](RULES.md).

## Sections

| Section | Folder | Status | Key result |
|---------|--------|--------|------------|
| S1: GenAI concepts | [s01-prompt-lab](s01-prompt-lab) | Done | qwen2.5:7b: 12/12 with few-shot; llama3.2: 11/12 zero-shot, 8/12 with 3 examples, 6/12 with 4 (2026-12-30) |
| S2: .NET + AI ecosystem | [s02-meai-providers](s02-meai-providers) | Done | llama3.2: 9.3 s first call, 28 ms from cache (2026-12-30) |
| S3: LLM providers | [s03-providers](s03-providers) | Done (Ollama; Azure not configured) | llama3.2: p50 6.71 s, max 9.41 s, JSON invalid (2026-12-30) |
| S4: text completion use cases | [s04-text-use-cases](s04-text-use-cases) | Done | extraction with rules in prompt: qwen2.5:7b 50/50 fields, llama3.2 47/50; schema only: 27/50 both (2026-12-30) |
| S5: AI chat app | [s05-chat-streaming](s05-chat-streaming) | Done | llama3.2: first text 2.96 s streaming vs 7.25 s without, total about the same (2026-12-30) |
