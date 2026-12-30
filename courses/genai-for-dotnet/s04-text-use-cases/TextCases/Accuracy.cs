using System.Text.RegularExpressions;

namespace TextCases;

/// <param name="Actual">Null when the model returned nothing that fits the record.</param>
public sealed record Extracted(Document Expected, Invoice? Actual);

public static class Accuracy
{
    public static readonly string[] Fields = ["vendor", "date", "total", "currency", "category"];

    public static bool IsCorrect(string field, Document expected, Invoice? actual) => actual is not null && field switch
    {
        "vendor" => Normalize(actual.Vendor) == Normalize(expected.Vendor),
        "date" => actual.Date == expected.Date,
        "total" => actual.Total == expected.Total,
        "currency" => actual.Currency == expected.Currency,
        "category" => actual.Category == expected.Category,
        _ => throw new ArgumentException($"Unknown field '{field}'."),
    };

    /// <summary>Correct values and documents for one field, optionally for one language only.</summary>
    public static (int Correct, int Count) Score(IEnumerable<Extracted> results, string field, string? language = null)
    {
        var chosen = results.Where(r => language is null || r.Expected.Language == language).ToList();
        return (chosen.Count(r => IsCorrect(field, r.Expected, r.Actual)), chosen.Count);
    }

    /// <summary>Documents that have item lines, and how many had exactly those amounts read.</summary>
    public static (int Correct, int Count) LineScore(IEnumerable<Extracted> results)
    {
        var chosen = results.Where(r => r.Expected.Lines.Length > 0).ToList();
        return (chosen.Count(r => (r.Actual?.LineAmounts ?? []).Order().SequenceEqual(r.Expected.Lines.Order())), chosen.Count);
    }

    // Case, punctuation and extra spaces do not count; the words must be the same.
    private static string Normalize(string? text) =>
        Regex.Replace(Regex.Replace(text ?? "", @"[\p{P}]", " "), @"\s+", " ").Trim().ToUpperInvariant();
}
