# Provider benchmark results

Measured on 2026-12-30: 5 fixed prompts, one run each, max 300 output tokens.

| Provider | Model | Calls OK | p50 (s) | Max (s) | Input tokens | Output tokens | Valid JSON |
|----------|-------|---------:|--------:|--------:|-------------:|--------------:|:----------:|
| Ollama | llama3.2 | 5/5 | 6.71 | 9.41 | 219 | 164 | no |

- AzureOpenAI: not configured (missing AzureOpenAI:Endpoint, AzureOpenAI:Deployment, AzureOpenAI:ApiKey (user-secrets)).

## Replies

**Ollama** - In one sentence, what is an embedding?

````text
An embedding is a mathematical representation of a vector or a sequence of vectors in a higher-dimensional space, where the original data points are mapped to points in this new space in a way that preserves their semantic meaning and relationships.
````

**Ollama** - Translate to Arabic: The meeting is moved to Monday morning.

````text
الاجتماع تم تحديده لسبت الصباح.
````

**Ollama** - A shop sells 3 notebooks for 12 dollars. What do 7 notebooks cost? Answer with the number only.

````text
28
````

**Ollama** - Write a two line product description for an invented desk lamp.

````text
Introducing the LuminaFlex, a revolutionary desk lamp that adjusts to your needs with its patented FlexiArm technology, allowing for seamless transitions between task lighting, ambient illumination, and focus-enhancing beam control. Its sleek, ergonomic design and energy-efficient LED lighting make it the perfect addition to any workspace, home office, or reading nook.
````

**Ollama** - Return only a JSON object, no other text, for an invented product: "name" (string), "price" (number), "tags" (array of 3 strings).

````text
{"name": "SmartGlow", "price": 99.99, "tags": ["Smart Home", "Energy Efficiency", "Sustainable"]}"
````
