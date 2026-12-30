using System.Globalization;
using System.Text;

namespace TextCases;

public sealed record ExtractionRun(string Prompt, List<Extracted> Results, double Seconds);

public sealed record ModelRun(
    string Model,
    List<ExtractionRun> Extractions,
    List<(Review Review, string Answer)> Sentiments,
    List<(Document Document, string Summary)> Summaries,
    List<(Translation Line, string Answer)> Translations);

public static class Report
{
    public static string Tables(IReadOnlyList<ModelRun> runs)
    {
        var md = new StringBuilder();
        md.AppendLine("### Extraction: field-level accuracy").AppendLine();
        md.AppendLine("| Model | Prompt | Language | vendor | date | total | currency | category | All fields |");
        md.AppendLine("|-------|--------|----------|:------:|:----:|:-----:|:--------:|:--------:|:----------:|");
        foreach (var run in runs)
            foreach (var extraction in run.Extractions)
                foreach (var (label, language) in new[] { ("English", "en"), ("Arabic", "ar"), ("Both", (string?)null) })
                {
                    var scores = Accuracy.Fields.Select(f => Accuracy.Score(extraction.Results, f, language)).ToList();
                    md.AppendLine($"| {run.Model} | {extraction.Prompt} | {label} | {string.Join(" | ", scores.Select(x => $"{x.Correct}/{x.Count}"))} | {scores.Sum(x => x.Correct)}/{scores.Sum(x => x.Count)} |");
                }

        md.AppendLine().AppendLine("### Extraction checks").AppendLine();
        md.AppendLine("| Model | Prompt | No result | Failed validation | Line amounts exact | Flagged as total mismatch | Avg (s) |");
        md.AppendLine("|-------|--------|----------:|------------------:|:------------------:|---------------------------|--------:|");
        foreach (var run in runs)
            foreach (var extraction in run.Extractions)
            {
                var results = extraction.Results;
                var flagged = results.Where(e => e.Actual is not null && Validator.TotalMismatch(e.Actual)).Select(e => e.Expected.Id).ToList();
                var lines = Accuracy.LineScore(results);
                md.AppendLine(string.Create(CultureInfo.InvariantCulture,
                    $"| {run.Model} | {extraction.Prompt} | {results.Count(e => e.Actual is null)} | {results.Count(e => e.Actual is not null && Validator.Validate(e.Actual).Count > 0)} | {lines.Correct}/{lines.Count} | {(flagged.Count == 0 ? "none" : string.Join(", ", flagged))} | {extraction.Seconds / results.Count:0.00} |"));
            }

        md.AppendLine().AppendLine("### Other tasks").AppendLine();
        md.AppendLine("| Model | Sentiment | One-line summaries |");
        md.AppendLine("|-------|:---------:|:------------------:|");
        foreach (var run in runs)
            md.AppendLine($"| {run.Model} | {run.Sentiments.Count(x => x.Answer == x.Review.Sentiment)}/{run.Sentiments.Count} | {run.Summaries.Count(x => x.Summary.Length > 0 && !x.Summary.Contains('\n'))}/{run.Summaries.Count} |");
        return md.ToString();
    }

    public static string Markdown(IReadOnlyList<ModelRun> runs, DateTime date)
    {
        var md = new StringBuilder();
        md.AppendLine("# S04 results").AppendLine();
        md.AppendLine($"Measured on {date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}, local Ollama, temperature 0, seed 42, one run. All data is synthetic.");
        md.AppendLine($"The planted total mismatch is {Data.PlantedAnomaly}.").AppendLine();
        md.AppendLine(Tables(runs));

        foreach (var run in runs)
        {
            md.AppendLine($"## {run.Model}").AppendLine();
            foreach (var extraction in run.Extractions)
            {
                md.AppendLine($"### Extraction, {extraction.Prompt}: wrong fields and validation errors").AppendLine();
                foreach (var e in extraction.Results)
                {
                    if (e.Actual is null) { md.AppendLine($"- {e.Expected.Id}: no result"); continue; }
                    foreach (var field in Accuracy.Fields.Where(f => !Accuracy.IsCorrect(f, e.Expected, e.Actual)))
                        md.AppendLine($"- {e.Expected.Id} {field}: expected `{Value(field, e.Expected)}`, got `{Value(field, e.Actual)}`");
                    foreach (var error in Validator.Validate(e.Actual))
                        md.AppendLine($"- {e.Expected.Id} validation: {error}");
                }
                md.AppendLine().AppendLine($"### Extraction, {extraction.Prompt}: line amounts read").AppendLine();
                foreach (var e in extraction.Results.Where(e => e.Actual is not null))
                    md.AppendLine($"- {e.Expected.Id}: [{string.Join("; ", (e.Actual!.LineAmounts ?? []).Select(x => x.ToString(CultureInfo.InvariantCulture)))}], total {e.Actual.Total.ToString(CultureInfo.InvariantCulture)}");
                md.AppendLine();
            }
            md.AppendLine("### Sentiment").AppendLine();
            foreach (var (review, answer) in run.Sentiments)
                md.AppendLine($"- {review.Text} -> {answer} (expected {review.Sentiment})");
            md.AppendLine().AppendLine("### Translations (not scored)").AppendLine();
            foreach (var (line, answer) in run.Translations)
                md.AppendLine($"- {line.Arabic}").AppendLine($"  - reference: {line.Reference}").AppendLine($"  - model: {answer.ReplaceLineEndings(" ")}");
            md.AppendLine().AppendLine("### Summaries (not scored)").AppendLine();
            foreach (var (document, summary) in run.Summaries)
                md.AppendLine($"- {document.Id}: {summary.ReplaceLineEndings(" ")}");
            md.AppendLine();
        }
        return md.ToString();
    }

    private static string Value(string field, Document d) => Format(field, d.Vendor, d.Date, d.Total, d.Currency, d.Category);
    private static string Value(string field, Invoice i) => Format(field, i.Vendor, i.Date, i.Total, i.Currency, i.Category);

    private static string Format(string field, string vendor, string date, decimal total, string currency, string category) => field switch
    {
        "vendor" => vendor,
        "date" => date,
        "total" => total.ToString(CultureInfo.InvariantCulture),
        "currency" => currency,
        _ => category,
    };
}
