using System.Text.Json;
using System.Text.RegularExpressions;

namespace PromptLab;

public sealed record Message(string Text, string Label);

public static class Labels
{
    public static readonly string[] All = ["Complaint", "Question", "Praise", "Request"];

    /// <summary>
    /// Free text answer: accepted only if exactly one of the four labels appears in it.
    /// "Complaint." is fine, "Complaint or Request" is not an answer.
    /// </summary>
    public static string? FromText(string answer)
    {
        var found = All.Where(l => Regex.IsMatch(answer, $@"\b{l}\b", RegexOptions.IgnoreCase)).ToArray();
        return found.Length == 1 ? found[0] : null;
    }

    /// <summary>
    /// Strict JSON answer: the whole reply must be {"label":"..."} with one property
    /// and an exact label. No code fences, no extra text.
    /// </summary>
    public static string? FromJson(string answer)
    {
        try
        {
            using var doc = JsonDocument.Parse(answer);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 1) return null;
            if (!root.TryGetProperty("label", out var label) || label.ValueKind != JsonValueKind.String) return null;
            return All.Contains(label.GetString()) ? label.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
