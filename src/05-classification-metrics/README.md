# 05 - Classification metrics: classic baseline vs LLM

## Goal

Classify 40 short synthetic customer messages as **complaint** or **not complaint** (20 English, 20 Arabic,
20 of each label, `Dataset.cs`) in three ways and compare them with proper metrics:

- (a1) **Keyword rule**: complaint if the text contains a word from a fixed list. No training.
- (a2) **Naive Bayes** written by hand (multinomial, add-one smoothing), evaluated with **leave-one-out**:
  train on 39 messages, predict the one left out, repeat 40 times. So it is never tested on a message it has seen.
- (b) **LLM** zero-shot through Ollama, JSON output, temperature 0.

For each: confusion matrix, accuracy, precision, recall, F1 ("complaint" is the positive class) and total time.

The dataset is tricky on purpose: polite complaints with no angry words, sarcasm ("Thanks a lot for delivering my
fridge with a huge dent"), and friendly messages that contain negative words ("No problem at all with the delay").

## How to run

```powershell
cd src/05-classification-metrics
dotnet run               # all three (about 1 minute for the LLM part on CPU)
dotnet run -- --no-llm   # only the two classic baselines, instant
```

## Real output from my run

```text
Samples: 40 (20 complaints, 20 not; 20 English, 20 Arabic)

Naive Bayes sanity check (train = test, memorisation only): 40/40 correct

== Keyword rule (fixed word list, no training) ==
                      predicted complaint   predicted not
  actual complaint             7 (TP)            13 (FN)
  actual not                   7 (FP)            13 (TN)
  wrong ids: 2 (missed), 3 (missed), 5 (missed), 7 (missed), 8 (missed), 9 (missed), 10 (missed), 15 (false alarm), 16 (false alarm), 19 (false alarm), 20 (false alarm), 23 (missed), 25 (missed), 26 (missed), 28 (missed), 29 (missed), 30 (missed), 35 (false alarm), 36 (false alarm), 39 (false alarm)

== Naive Bayes (leave-one-out, trained on the other 39) ==
                      predicted complaint   predicted not
  actual complaint             2 (TP)            18 (FN)
  actual not                  10 (FP)            10 (TN)
  wrong ids: 1 (missed), 2 (missed), 3 (missed), 4 (missed), 5 (missed), 6 (missed), 8 (missed), 9 (missed), 10 (missed), 11 (false alarm), 12 (false alarm), 13 (false alarm), 14 (false alarm), 15 (false alarm), 17 (false alarm), 20 (false alarm), 22 (missed), 23 (missed), 24 (missed), 25 (missed), 26 (missed), 27 (missed), 28 (missed), 29 (missed), 30 (missed), 32 (false alarm), 33 (false alarm), 39 (false alarm)

== LLM (qwen2.5:7b-instruct-q4_K_M) (zero-shot, 3773 prompt + 342 output tokens, 0 unreadable answers) ==
                      predicted complaint   predicted not
  actual complaint            18 (TP)             2 (FN)
  actual not                   0 (FP)            20 (TN)
  wrong ids: 22 (missed), 29 (missed)

Accuracy by language:
  Keyword rule                         English 9/20   Arabic 11/20
  Naive Bayes                          English 4/20   Arabic 8/20
  LLM (qwen2.5:7b-instruct-q4_K_M)     English 20/20   Arabic 18/20
```

| Classifier | Accuracy | Precision | Recall | F1 | Total time | Per message |
|------------|---------:|----------:|-------:|---:|-----------:|------------:|
| Keyword rule | 50.0% | 50.0% | 35.0% | 41.2% | 0.001 s | 0.03 ms |
| Naive Bayes | 30.0% | 16.7% | 10.0% | 12.5% | 0.008 s | 0.21 ms |
| LLM (qwen2.5:7b-instruct-q4_K_M) | 95.0% | 100.0% | 90.0% | 94.7% | 67.669 s | 1691.72 ms |

Notes on these numbers:

- The LLM missed two Arabic complaints: 22 (the duplicated amount on an invoice, phrased as a polite request) and
  29 (the sarcastic thank-you).
- The keyword rule is at coin-flip level: the tricky messages were written to break exactly this kind of rule.
- Naive Bayes is **below** 50%. The code is not broken (it gets 40/40 when tested on its own training data, which
  only proves it can memorise). The likely reason, not tested separately: 39 short messages are far too few, the
  two classes talk about the same things (deliveries, invoices, drivers), and removing a message from a balanced
  set tilts the remaining data slightly against its own class.

## Short conclusion: when the classic approach is better

Not here. On this dataset the LLM wins clearly on quality (95% vs 50% and 30% accuracy), with no training data at all.

But the same run shows where the classic side is stronger:

- **Speed and cost**: 0.03-0.21 ms per message against about 1,700 ms on this machine. That is roughly
  10,000 to 50,000 times faster, with no GPU, no model in memory and no token cost.
- **Same answer every time and easy to explain**: a keyword hit or a word probability can be shown to a user;
  the LLM's two misses cannot be explained from the outside.

So a classic classifier is the better choice when the categories are separated by clear vocabulary, when there
are **many** labelled examples (thousands, not 39), when volume is high or latency matters, or when the decision
must be reproducible and auditable. An LLM is the better choice when there is little or no training data and the
meaning depends on tone, politeness or sarcasm, as in this set. This run did not test the "many labelled examples"
case; that part of the conclusion is general knowledge, not something these 40 messages prove.

## What I learned (Mohamed writes this)

