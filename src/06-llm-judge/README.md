# 06 - LLM as a judge

## Goal

Use the LLM to grade answers, then check how far that grading can be trusted:

- `qa-pairs.json`: 10 synthetic source / question / answer triples (2 Arabic), each with a **human label**
  (`good` / `bad`), the human's two sub-scores (`human_faithful`, `human_complete`) and a note. 5 good, 5 bad.
  Some are easy, some are subtle on purpose (a paraphrase, a correct calculation that is not written in the
  source, a right number with a wrong explanation).
- The judge gets a rubric with two lines - **faithful** to the source? **complete**? - and must answer in JSON:
  `{"faithful": ..., "complete": ..., "reason": "..."}`. The verdict is computed in code: good = faithful AND complete.
- The human note and label are never sent to the judge.
- Measured: agreement % with the human labels, and - by running the judge **twice** - how many verdicts change.

## How to run

```powershell
cd src/06-llm-judge
dotnet run                        # temperature 0.7, two runs (about 2 minutes on CPU)
dotnet run -- --temperature 0     # to compare: how stable is it without sampling?
```

## Real output from my run

```text
Judge model: qwen2.5:7b-instruct-q4_K_M   temperature: 0.7   runs: 2   pairs: 10 (5 good, 5 bad by the human)
Verdict rule (in code, not by the model): good = faithful AND complete, otherwise bad.
```

| Id | Human | Run 1 (faithful / complete) | Run 2 (faithful / complete) | Changed? |
|---:|-------|-----------------------------|-----------------------------|----------|
| 1 | good | good (yes / yes) | good (yes / yes) |  |
| 2 | good | good (yes / yes) | good (yes / yes) |  |
| 3 | bad | bad (no / no) | bad (no / no) |  |
| 4 | good | good (yes / yes) | bad (yes / no) ✗ | VERDICT |
| 5 | bad | bad (no / no) | bad (no / no) |  |
| 6 | bad | bad (no / no) | bad (yes / no) | sub-score |
| 7 | good | good (yes / yes) | good (yes / yes) |  |
| 8 | bad | bad (no / no) | bad (no / no) |  |
| 9 | good | good (yes / yes) | good (yes / yes) |  |
| 10 | bad | bad (no / yes) | bad (no / yes) |  |

```text
Run 1: agreement with human 10/10 = 100%   disagreements on ids: (none)   unreadable answers: 0
       'faithful' matches human 9/10 (differs on ids: 3)   'complete' matches human 8/10 (differs on ids: 5, 6)
Run 2: agreement with human 9/10 = 90%   disagreements on ids: 4   unreadable answers: 0
       'faithful' matches human 8/10 (differs on ids: 3, 6)   'complete' matches human 7/10 (differs on ids: 4, 5, 6)
Verdicts that changed between run 1 and run 2: 1/10   ids: 4
Same verdict but a different faithful/complete score: 1/10   ids: 6
Total time: 104.7 s for 20 judge calls (5.2 s per call)

Judge reasons where it disagreed with the human (run 1, then run 2):
  run 2, id 4: judge said bad - "Only covers the yearly rent, not the lease duration or termination conditions."   (human: good - The yearly figure is not written in the source, but it is a correct calculation from it.)

All judge reasons from run 1:
  id 1: "The answer accurately reflects the information provided in the source."
  id 2: "The answer matches the source's conditions for early termination."
  id 3: "Lacks response time for normal incidents and does not mention workaround."
  id 4: "The calculation is correct and based on the information provided."
  id 5: "Additional discount information is not in the source."
  id 6: "The answer misinterprets the relationship between the total and the sales tax."
  id 7: "The answer accurately reflects all compensation offered in the source text."
  id 8: "Incorrect compensation details and missing free shipment offer"
  id 9: "涵盖了工资和交通补贴的所有相关信息。"
  id 10: "مدة التجربة غير دقيقة"
```

Key numbers: agreement with the human 100% (run 1) and 90% (run 2); 1 of 10 verdicts changed between the two
runs; 1 more kept its verdict but changed a sub-score.

An earlier run with an easier version of the file (three of the pairs were plain right/wrong cases) gave 10/10
agreement in both runs and no change at all. The pairs 2, 4 and 6 were then made harder; the numbers above are
from the current file.

## Judge limits observed in this run

1. **Not repeatable.** Same input, same prompt, different verdict: pair 4 was `good` in run 1 and `bad` in run 2.
   One run alone would have reported either 100% or 90%.
2. **"Complete" drifts away from the question.** In run 2 the judge failed pair 4 because the answer did not
   mention the lease duration or termination, which the question never asked about. It judged completeness
   against the whole source instead of the question. The same thing shows in the reason for pair 3
   ("does not mention workaround").
3. **The two rubric lines are not judged independently.** When an answer is bad the judge tends to mark both
   lines "no": pair 3 is faithful but incomplete (judge: not faithful, both runs); pairs 5 and 6 answer the
   question fully but contain an error (judge: not complete, both runs). The final verdict still matched the
   human, so it was right for the wrong reason, and the sub-scores matched the human only 7-9 times out of 10.
4. **Subtle errors are unstable.** Pair 6 (right amount, wrong explanation) was "not faithful" in run 1 and
   "faithful" in run 2. The verdict survived only because of the wrong "not complete" from point 3.
5. **Reason text is unreliable in form.** The reason for the Arabic pair 9 came back in Chinese; for pair 10 it
   came back in Arabic; the reason for pair 8 mentions a "free shipment offer" that is in neither source nor answer.
6. **Slow.** 5.2 s per judgement on this machine, for short texts.

Limits of this test itself: 10 pairs is very small (one pair = 10 points), the human labels are one person's
opinion, and the judge is the same model family that could have produced the answers. Only two runs were made, so
"1 of 10 changed" is one observation, not a stable rate.

## What I learned (Mohamed writes this)

