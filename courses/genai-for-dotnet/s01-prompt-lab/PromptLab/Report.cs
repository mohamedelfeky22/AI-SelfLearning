using System.Globalization;
using System.Text;

namespace PromptLab;

public sealed record Answer(Message Message, string Raw, string? Predicted, double Seconds, long? InputTokens, long? OutputTokens)
{
    public bool Correct => Predicted == Message.Label;
}

public sealed record Run(string Model, string Style, IReadOnlyList<Answer> Answers)
{
    public int Correct => Answers.Count(a => a.Correct);
    public int Unparsed => Answers.Count(a => a.Predicted is null);
    public double AverageSeconds => Answers.Average(a => a.Seconds);

    /// <summary>Total tokens, or null when the provider did not report usage for every call.</summary>
    public long? InputTokens => Total(a => a.InputTokens);
    public long? OutputTokens => Total(a => a.OutputTokens);

    private long? Total(Func<Answer, long?> pick) =>
        Answers.All(a => pick(a) is not null) ? Answers.Sum(a => pick(a)!.Value) : null;
}

public static class Report
{
    public static string Table(IEnumerable<Run> runs)
    {
        var table = new StringBuilder();
        table.AppendLine("| Model | Prompt style | Accuracy | Unparsed | Avg latency (s) | Input tokens | Output tokens |");
        table.AppendLine("|-------|--------------|---------:|---------:|----------------:|-------------:|--------------:|");
        foreach (var r in runs)
            table.AppendLine(string.Create(CultureInfo.InvariantCulture,
                $"| {r.Model} | {r.Style} | {r.Correct}/{r.Answers.Count} ({100.0 * r.Correct / r.Answers.Count:0.0}%) | {r.Unparsed} | {r.AverageSeconds:0.00} | {r.InputTokens?.ToString() ?? "n/a"} | {r.OutputTokens?.ToString() ?? "n/a"} |"));
        return table.ToString();
    }

    public static string Markdown(IReadOnlyList<Run> runs, DateTime date)
    {
        var md = new StringBuilder();
        md.AppendLine("# Prompt Lab results").AppendLine();
        md.AppendLine($"Measured on {date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}, local Ollama, temperature 0, seed 42.");
        md.AppendLine("Token counts are totals over the 12 messages. Latency is wall-clock time per call, after one warm-up call.").AppendLine();
        md.AppendLine(Table(runs));
        md.AppendLine("## Wrong answers").AppendLine();
        md.AppendLine("| Model | Prompt style | Message | Correct label | Model reply |");
        md.AppendLine("|-------|--------------|---------|---------------|-------------|");
        foreach (var r in runs)
            foreach (var a in r.Answers.Where(a => !a.Correct))
                md.AppendLine($"| {r.Model} | {r.Style} | {Cell(a.Message.Text)} | {a.Message.Label} | {Cell(a.Raw)} |");
        return md.ToString();
    }

    private static string Cell(string text) => text.ReplaceLineEndings(" ").Replace("|", "\\|").Trim();
}
