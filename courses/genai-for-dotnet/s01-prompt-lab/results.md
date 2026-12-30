# Prompt Lab results

Measured on 2026-12-29, local Ollama, temperature 0, seed 42.
The `few-shot-4` rows were added later, on 2026-12-30, in a separate run of that style only.
Token counts are totals over the 12 messages. Latency is wall-clock time per call, after one warm-up call.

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

## Wrong answers

| Model | Prompt style | Message | Correct label | Model reply |
|-------|--------------|---------|---------------|-------------|
| llama3.2 | zero-shot | هل يمكنني استخدام نفس الحساب على جهازين؟ | Question | Request |
| llama3.2 | few-shot | What time does your downtown branch close on Fridays? | Question | Complaint |
| llama3.2 | few-shot | هل يمكنني استخدام نفس الحساب على جهازين؟ | Question | Complaint Question Request Praise |
| llama3.2 | few-shot | أرجو إلغاء اشتراكي ابتداءً من الشهر القادم. | Request | Complaint |
| llama3.2 | few-shot | كم تستغرق عملية استرداد المبلغ عادةً؟ | Question | Complaint Question Request Complaint |
| llama3.2 | system+json | كم تستغرق عملية استرداد المبلغ عادةً؟ | Question | {"label": "Request"} |
| qwen2.5:7b-instruct-q4_K_M | zero-shot | هل يمكنني استخدام نفس الحساب على جهازين؟ | Question | Request |
| qwen2.5:7b-instruct-q4_K_M | system+json | هل يمكنني استخدام نفس الحساب على جهازين؟ | Question | {"label": "Request"} |
| llama3.2 | few-shot-4 | The support agent solved my problem in five minutes. Fantastic service! | Praise | Complaint |
| llama3.2 | few-shot-4 | هل يمكنني استخدام نفس الحساب على جهازين؟ | Question | Complaint Question Praise Request |
| llama3.2 | few-shot-4 | شكراً لكم، المنتج ممتاز وجودته فاقت توقعاتي. | Praise | Complaint |
| llama3.2 | few-shot-4 | أرجو إلغاء اشتراكي ابتداءً من الشهر القادم. | Request | Complaint |
| llama3.2 | few-shot-4 | كم تستغرق عملية استرداد المبلغ عادةً؟ | Question | Complaint Question Praise Request Complaint |
| llama3.2 | few-shot-4 | فريق التوصيل كان محترماً وسريعاً للغاية، أحسنتم. | Praise | Complaint |
