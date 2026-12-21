# 04 - RAG retrieval evaluation

## Goal

Measure the retrieval half of RAG instead of guessing: which chunk size and which search method find the right document?

- **Corpus**: 15 synthetic documents (5 contracts, 5 invoices, 5 letters; 6 of them Arabic), `Corpus.cs`.
  Documents of the same type share standard closing clauses on purpose, like real ones do.
- **Chunking**: fixed character windows of 300 / 800 / 1200 chars with 100 chars overlap.
- **Methods**:
  - **BM25** written by hand (`Retrieval.cs`), with a small tokenizer (lower-case, stop words, light Arabic
    normalisation: diacritics removed, `أ إ آ -> ا`, `ة -> ه`, definite article `ال` stripped). No stemming.
  - **Embeddings** (optional): `bge-m3` through Ollama `/api/embed`, cosine similarity.
  - **Hybrid**: both score lists scaled to 0..1 per question, then `0.5 * BM25 + 0.5 * embeddings`.
- **Golden set**: 12 questions, each with the id of the one correct document (English, Arabic, paraphrases and
  two cross-lingual questions).
- **Metric**: recall@k = share of questions whose correct document is in the top k. Documents are ranked by their
  best chunk. No LLM answer is generated in this exercise.

## How to run

```powershell
cd src/04-rag-eval
dotnet run                # BM25 + embeddings + hybrid (needs bge-m3 in Ollama)
dotnet run -- --no-embed  # BM25 only, no model needed
```

If `/api/embed` fails (model missing, Ollama stopped) the program says so and continues with BM25 only.

## Real output from my run

```text
Documents: 15 (6 Arabic), average length 1312 chars. Questions: 12.
Embeddings: bge-m3 via http://localhost:11434/api/embed, 1024 dimensions.
```

| Chunk size | Method | Chunks | recall@1 | recall@3 | recall@5 | Index + query time |
|-----------:|--------|-------:|---------:|---------:|---------:|-------------------:|
| 300 | BM25 | 98 | 66.7% | 83.3% | 83.3% | 0.01 s |
| 300 | Embeddings | 98 | 91.7% | 100.0% | 100.0% | 14.93 s |
| 300 | Hybrid 0.5/0.5 | 98 | 75.0% | 91.7% | 91.7% | 14.94 s |
| 800 | BM25 | 35 | 66.7% | 83.3% | 83.3% | 0.00 s |
| 800 | Embeddings | 35 | 91.7% | 100.0% | 100.0% | 12.97 s |
| 800 | Hybrid 0.5/0.5 | 35 | 75.0% | 91.7% | 91.7% | 12.97 s |
| 1200 | BM25 | 20 | 58.3% | 83.3% | 83.3% | 0.00 s |
| 1200 | Embeddings | 20 | 91.7% | 100.0% | 100.0% | 12.55 s |
| 1200 | Hybrid 0.5/0.5 | 20 | 66.7% | 91.7% | 91.7% | 12.55 s |

Rank of the correct document per question (1 = best, `-` = not in the top 5):

| Q | Doc | BM25-300 | Emb-300 | Hyb-300 | BM25-800 | Emb-800 | Hyb-800 | BM25-1200 | Emb-1200 | Hyb-1200 | Question |
|--:|-----|--:|--:|--:|--:|--:|--:|--:|--:|--:|----------|
| 1 | C01 | 2 | 1 | 1 | 1 | 1 | 1 | 2 | 1 | 2 | What is the monthly rent for the Cedar Street office in the lease? |
| 2 | C03 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | How quickly must the software vendor respond to a critical incident? |
| 3 | C02 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | How many days before the renewal date must the cleaning contract be cancelled? |
| 4 | I02 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | Which invoice charges for toner cartridges? |
| 5 | I03 | 1 | 1 | 1 | 2 | 1 | 1 | 2 | 1 | 1 | How much extra was billed for fuel on the trucking job? |
| 6 | L02 | 2 | 2 | 2 | 1 | 2 | 1 | 1 | 2 | 1 | What did the company give the garden centre to make up for the late shipment? |
| 7 | L03 | 1 | 1 | 1 | 2 | 1 | 2 | 2 | 1 | 2 | By what percentage will the landlord raise the rent? |
| 8 | C05 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | ما هي مدة فترة التجربة في عقد العمل؟ |
| 9 | I05 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | كم يبلغ إجمالي فاتورة صيانة المكيفات؟ |
| 10 | C04 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | 1 | ما الغرامة التي يدفعها المورد إذا تأخر في تسليم مواد التعبئة؟ |
| 11 | L04 | - | 1 | - | - | 1 | - | - | 1 | - | What is the deadline in the payment reminder letter for settling the overdue amount? |
| 12 | C03 | - | 1 | 2 | - | 1 | 2 | - | 1 | 2 | ما هو زمن الاستجابة للأعطال الحرجة في اتفاقية صيانة البرمجيات؟ |

What the numbers show (facts from this run, not conclusions):

- Embeddings: recall@1 91.7%, recall@3 100% at every chunk size. BM25: recall@1 58-67%, recall@3 83.3%.
- BM25 gets 0 on both cross-lingual questions (11 and 12): an English question shares no word with an Arabic
  document. That alone caps BM25 at 83.3%.
- Hybrid 0.5/0.5 is **worse** than embeddings alone here. Question 11: embeddings rank the right document first,
  BM25 gives full score to English documents that merely share words like "letter" and "payment", and the average
  pushes the right document out of the top 5.
- Chunk size made little difference on this small corpus; the only change is BM25 recall@1 dropping from 66.7% to
  58.3% at 1200 chars.
- The one question embeddings miss at rank 1 (question 6) is a pair of near-twin documents: the complaint letter
  and the reply to it.
- BM25 took about 0.01 s; embedding the chunks took 12-15 s per chunk size on CPU.

Limits of this measurement: 12 questions means one question is 8.3 points, so small differences are noise. The corpus
has 15 documents; recall@5 is easy when a third of the corpus is returned. The questions were written by the same
author as the documents.

## What I learned (Mohamed writes this)

