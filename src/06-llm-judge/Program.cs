// Exercise 06 - LLM as a judge: does it agree with a human, and does it agree with itself?
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lab.Shared;

Console.OutputEncoding = Encoding.UTF8;
var inv = CultureInfo.InvariantCulture;

// The judge runs twice. With temperature 0 both runs would be (almost) identical, which hides the instability,
// so the default is a normal sampling temperature. Try: dotnet run -- --temperature 0
double temperature = 0.7;
int ti = Array.IndexOf(args, "--temperature");
if (ti >= 0 && ti + 1 < args.Length) temperature = double.Parse(args[ti + 1], inv);
const int Runs = 2;

var path = Path.Combine(AppContext.BaseDirectory, "qa-pairs.json");
var pairs = JsonSerializer.Deserialize<List<QaPair>>(await File.ReadAllTextAsync(path))!;

const string Rubric =
    "You are a strict judge of answers. You get a SOURCE text, a QUESTION and an ANSWER.\n" +
    "Judge the ANSWER using only the SOURCE, with this rubric:\n" +
    "1. faithful: true only if every fact and number in the answer is supported by the source. " +
    "Anything wrong or not in the source makes it false.\n" +
    "2. complete: true only if the answer covers everything the question asks for.\n" +
    "Reply with JSON only: {\"faithful\": true or false, \"complete\": true or false, \"reason\": \"one short sentence\"}";

using var ollama = new OllamaApi();
Console.WriteLine($"Judge model: {ollama.Model}   temperature: {temperature.ToString(inv)}   runs: {Runs}   pairs: {pairs.Count} ({pairs.Count(p => p.HumanLabel == "good")} good, {pairs.Count(p => p.HumanLabel == "bad")} bad by the human)");
Console.WriteLine("Verdict rule (in code, not by the model): good = faithful AND complete, otherwise bad.");
Console.WriteLine();

var verdicts = new Judgement[Runs][];
var total = Stopwatch.StartNew();
for (int run = 0; run < Runs; run++)
{
    verdicts[run] = new Judgement[pairs.Count];
    for (int i = 0; i < pairs.Count; i++)
    {
        var p = pairs[i];
        var prompt = $"SOURCE:\n{p.Source}\n\nQUESTION:\n{p.Question}\n\nANSWER:\n{p.Answer}";
        var r = await ollama.ChatAsync(prompt, system: Rubric, json: true, temperature: temperature, numPredict: 150);
        verdicts[run][i] = Parse(r.Content);
        Console.Write('.');
    }
    Console.WriteLine($" run {run + 1} done");
}
total.Stop();
await ollama.UnloadAsync();
Console.WriteLine();

// ---- per pair -----------------------------------------------------------------------------------
Console.WriteLine("| Id | Human | Run 1 (faithful / complete) | Run 2 (faithful / complete) | Changed? |");
Console.WriteLine("|---:|-------|-----------------------------|-----------------------------|----------|");
for (int i = 0; i < pairs.Count; i++)
{
    var a = verdicts[0][i];
    var b = verdicts[1][i];
    string changed = a.Verdict != b.Verdict ? "VERDICT" : (a.Faithful != b.Faithful || a.Complete != b.Complete) ? "sub-score" : "";
    Console.WriteLine($"| {pairs[i].Id} | {pairs[i].HumanLabel} | {Cell(a, pairs[i])} | {Cell(b, pairs[i])} | {changed} |");
}
Console.WriteLine();

// ---- summary ------------------------------------------------------------------------------------
for (int run = 0; run < Runs; run++)
{
    int agree = pairs.Where((p, i) => verdicts[run][i].Verdict == p.HumanLabel).Count();
    int invalid = verdicts[run].Count(v => v.Verdict == "invalid");
    var wrong = pairs.Where((p, i) => verdicts[run][i].Verdict != p.HumanLabel).Select(p => p.Id);
    Console.WriteLine($"Run {run + 1}: agreement with human {agree}/{pairs.Count} = {(100.0 * agree / pairs.Count).ToString("0", inv)}%   disagreements on ids: {Join(wrong)}   unreadable answers: {invalid}");

    // The final verdict can be right for the wrong reason, so also compare each rubric line with the human.
    var faithfulWrong = pairs.Where((p, i) => verdicts[run][i].Faithful != p.HumanFaithful).Select(p => p.Id).ToList();
    var completeWrong = pairs.Where((p, i) => verdicts[run][i].Complete != p.HumanComplete).Select(p => p.Id).ToList();
    Console.WriteLine($"       'faithful' matches human {pairs.Count - faithfulWrong.Count}/{pairs.Count} (differs on ids: {Join(faithfulWrong)})   'complete' matches human {pairs.Count - completeWrong.Count}/{pairs.Count} (differs on ids: {Join(completeWrong)})");
}
var flipped = pairs.Where((p, i) => verdicts[0][i].Verdict != verdicts[1][i].Verdict).Select(p => p.Id).ToList();
var subFlipped = pairs.Where((p, i) => verdicts[0][i].Verdict == verdicts[1][i].Verdict &&
    (verdicts[0][i].Faithful != verdicts[1][i].Faithful || verdicts[0][i].Complete != verdicts[1][i].Complete)).Select(p => p.Id).ToList();
Console.WriteLine($"Verdicts that changed between run 1 and run 2: {flipped.Count}/{pairs.Count}   ids: {Join(flipped)}");
Console.WriteLine($"Same verdict but a different faithful/complete score: {subFlipped.Count}/{pairs.Count}   ids: {Join(subFlipped)}");
Console.WriteLine($"Total time: {total.Elapsed.TotalSeconds.ToString("0.0", inv)} s for {Runs * pairs.Count} judge calls ({(total.Elapsed.TotalSeconds / (Runs * pairs.Count)).ToString("0.0", inv)} s per call)");
Console.WriteLine();

Console.WriteLine("Judge reasons where it disagreed with the human (run 1, then run 2):");
for (int run = 0; run < Runs; run++)
    for (int i = 0; i < pairs.Count; i++)
        if (verdicts[run][i].Verdict != pairs[i].HumanLabel)
            Console.WriteLine($"  run {run + 1}, id {pairs[i].Id}: judge said {verdicts[run][i].Verdict} - \"{verdicts[run][i].Reason}\"   (human: {pairs[i].HumanLabel} - {pairs[i].HumanNote})");
if (Enumerable.Range(0, Runs).All(run => pairs.Where((p, i) => verdicts[run][i].Verdict != p.HumanLabel).Count() == 0))
    Console.WriteLine("  (none)");
Console.WriteLine();

Console.WriteLine("All judge reasons from run 1:");
for (int i = 0; i < pairs.Count; i++)
    Console.WriteLine($"  id {pairs[i].Id}: \"{verdicts[0][i].Reason}\"");
return;

static string Join(IEnumerable<int> ids)
{
    var list = ids.ToList();
    return list.Count == 0 ? "(none)" : string.Join(", ", list);
}

static string Cell(Judgement j, QaPair p) =>
    j.Verdict == "invalid"
        ? "invalid JSON"
        : $"{j.Verdict} ({(j.Faithful ? "yes" : "no")} / {(j.Complete ? "yes" : "no")}){(j.Verdict == p.HumanLabel ? "" : " ✗")}";

static Judgement Parse(string json)
{
    try
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !TryBool(root, "faithful", out bool faithful) ||
            !TryBool(root, "complete", out bool complete))
            return new Judgement(false, false, "invalid", "missing faithful/complete in: " + json.ReplaceLineEndings(" "));
        string reason = root.TryGetProperty("reason", out var r) && r.ValueKind == JsonValueKind.String ? r.GetString()! : "";
        return new Judgement(faithful, complete, faithful && complete ? "good" : "bad", reason);
    }
    catch (JsonException)
    {
        return new Judgement(false, false, "invalid", "not JSON: " + json.ReplaceLineEndings(" "));
    }
}

// Accepts true/false and also the strings "true"/"false", which small models sometimes produce.
static bool TryBool(JsonElement root, string name, out bool value)
{
    value = false;
    if (!root.TryGetProperty(name, out var v)) return false;
    if (v.ValueKind is JsonValueKind.True or JsonValueKind.False) { value = v.GetBoolean(); return true; }
    return v.ValueKind == JsonValueKind.String && bool.TryParse(v.GetString(), out value);
}

record Judgement(bool Faithful, bool Complete, string Verdict, string Reason);

record QaPair(
    [property: JsonPropertyName("id")] int Id,
    [property: JsonPropertyName("source")] string Source,
    [property: JsonPropertyName("question")] string Question,
    [property: JsonPropertyName("answer")] string Answer,
    [property: JsonPropertyName("human_label")] string HumanLabel,
    [property: JsonPropertyName("human_faithful")] bool HumanFaithful,
    [property: JsonPropertyName("human_complete")] bool HumanComplete,
    [property: JsonPropertyName("human_note")] string HumanNote); // the note is never sent to the judge
